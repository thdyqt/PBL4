using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace WindowsFormsApp.Download
{
    /// <summary>
    /// Một phần của file: byte [Start, End] (đóng hai đầu).
    /// Hỗ trợ chia nhỏ luồng động (Dynamic Segment Splitting / Work Stealing kiểu IDM) an toàn đa luồng.
    /// Downloaded chỉ tăng SAU KHI dữ liệu đã được ghi xuống đĩa.
    /// </summary>
    public sealed class Segment
    {
        private readonly object _lock = new object();
        private long _end;
        private long _downloaded;
        private long _inFlight;
        private long _flushedDownloaded;
        private readonly List<SegmentCheckpoint> _checkpoints = new List<SegmentCheckpoint>();
        private int _finished;

        public Segment(int index, long start, long end)
        {
            Index = index;
            Start = start;
            _end = end;
        }

        public int Index { get; }
        public long Start { get; }

        public long End
        {
            get { lock (_lock) return _end; }
        }

        public long Length
        {
            get { lock (_lock) return _end - Start + 1; }
        }

        public long Downloaded => Interlocked.Read(ref _downloaded);
        public long NextByte => Start + Downloaded;
        public long FlushedDownloaded { get { lock (_lock) return _flushedDownloaded; } }

        public List<SegmentCheckpoint> GetCheckpointsSnapshot()
        {
            lock (_lock)
            {
                return _checkpoints
                    .Select(c => new SegmentCheckpoint
                    {
                        Downloaded = c.Downloaded,
                        SampleLength = c.SampleLength,
                        Sha256 = c.Sha256
                    })
                    .ToList();
            }
        }

        /// <summary>
        /// Ghi nhận mốc byte đã được flush bền vững xuống đĩa kèm mã băm SHA-256 của khối dữ liệu.
        /// Giữ toàn bộ danh sách khối liên tục để phủ kín từ offset 0 tới FlushedDownloaded (không cắt 16 mốc).
        /// </summary>
        public void RecordFlushCheckpoint(long flushedDownloaded, int sampleLength, string sha256)
        {
            lock (_lock)
            {
                if (flushedDownloaded > _flushedDownloaded)
                    _flushedDownloaded = flushedDownloaded;

                if (sampleLength > 0 && !string.IsNullOrEmpty(sha256))
                {
                    int idx = _checkpoints.FindIndex(c => c.Downloaded == flushedDownloaded);
                    var cp = new SegmentCheckpoint
                    {
                        Downloaded = flushedDownloaded,
                        SampleLength = sampleLength,
                        Sha256 = sha256
                    };
                    if (idx >= 0) _checkpoints[idx] = cp;
                    else _checkpoints.Add(cp);

                    _checkpoints.Sort((a, b) => a.Downloaded.CompareTo(b.Downloaded));
                }
            }
        }

        /// <summary>
        /// Trả về vị trí cuối cùng được phủ kín liên tục từ offset 0 bởi các khối đủ blockSize.
        /// Nếu khối cuối là khối lẻ (&lt; blockSize), dừng trước khối lẻ để khi tải thêm sẽ băm lại trọn khối.
        /// </summary>
        public long GetContiguousCheckpointEnd(long blockSize)
        {
            lock (_lock)
            {
                if (_checkpoints.Count == 0) return 0;
                long expected = 0;
                foreach (var cp in _checkpoints.OrderBy(c => c.Downloaded))
                {
                    if (cp == null || cp.SampleLength <= 0 || string.IsNullOrEmpty(cp.Sha256))
                        break;
                    if (cp.Downloaded - cp.SampleLength != expected)
                        break;
                    if (cp.SampleLength < blockSize)
                        break;
                    expected = cp.Downloaded;
                }
                return expected;
            }
        }

        /// <summary>
        /// Thay thế toàn bộ danh sách checkpoint liên tục của phân đoạn và cập nhật mốc FlushedDownloaded.
        /// </summary>
        public void SetContiguousCheckpoints(long flushedDownloaded, List<SegmentCheckpoint> fullBlockList)
        {
            lock (_lock)
            {
                if (flushedDownloaded > _flushedDownloaded)
                    _flushedDownloaded = flushedDownloaded;

                _checkpoints.Clear();
                if (fullBlockList != null)
                {
                    foreach (var cp in fullBlockList.OrderBy(c => c.Downloaded))
                    {
                        if (cp != null && cp.SampleLength > 0 && !string.IsNullOrEmpty(cp.Sha256))
                        {
                            _checkpoints.Add(new SegmentCheckpoint
                            {
                                Downloaded = cp.Downloaded,
                                SampleLength = cp.SampleLength,
                                Sha256 = cp.Sha256
                            });
                        }
                    }
                }
            }
        }

        public long Remaining
        {
            get
            {
                lock (_lock)
                {
                    long safeNext = Start + Interlocked.Read(ref _downloaded) + _inFlight;
                    long rem = _end - safeNext + 1;
                    return rem > 0 ? rem : 0;
                }
            }
        }

        public bool Finished
        {
            get { return Volatile.Read(ref _finished) == 1; }
            set { Volatile.Write(ref _finished, value ? 1 : 0); }
        }

        public void Add(int bytes)
        {
            Interlocked.Add(ref _downloaded, bytes);
        }

        public void Restore(long downloaded, bool finished, long flushedDownloaded = -1, List<SegmentCheckpoint> checkpoints = null)
        {
            lock (_lock)
            {
                _inFlight = 0;
                Interlocked.Exchange(ref _downloaded, downloaded);
                _flushedDownloaded = flushedDownloaded >= 0 ? flushedDownloaded : downloaded;
                Finished = finished;
                _checkpoints.Clear();
                if (checkpoints != null)
                {
                    foreach (var cp in checkpoints)
                    {
                        if (cp != null && cp.Downloaded <= downloaded)
                        {
                            _checkpoints.Add(new SegmentCheckpoint
                            {
                                Downloaded = cp.Downloaded,
                                SampleLength = cp.SampleLength,
                                Sha256 = cp.Sha256
                            });
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Giữ chỗ an toàn trước khi ghi dữ liệu xuống đĩa để TrySplit không cắt vào vùng byte đang ghi dở.
        /// </summary>
        public int BeginWrite(int requestedBytes)
        {
            lock (_lock)
            {
                long avail = _end - (Start + Interlocked.Read(ref _downloaded)) + 1;
                if (avail <= 0 || requestedBytes <= 0)
                {
                    _inFlight = 0;
                    return 0;
                }
                int allowed = (int)Math.Min(requestedBytes, avail);
                _inFlight = allowed;
                return allowed;
            }
        }

        /// <summary>
        /// Chốt số byte đã ghi xong xuống đĩa và giải phóng vùng giữ chỗ _inFlight.
        /// </summary>
        public void CommitWrite(int writtenBytes)
        {
            lock (_lock)
            {
                Interlocked.Add(ref _downloaded, writtenBytes);
                _inFlight = 0;
            }
        }

        /// <summary>
        /// Hủy vùng giữ chỗ _inFlight khi thao tác ghi đĩa phát sinh ngoại lệ hoặc bị hủy.
        /// </summary>
        public void CancelWrite()
        {
            lock (_lock)
            {
                _inFlight = 0;
            }
        }

        /// <summary>
        /// Thuật toán Dynamic Segment Splitting của IDM (Work Stealing):
        /// Cắt đôi phạm vi byte chưa tải còn lại [NextByte, _end].
        /// Phân đoạn hiện tại giữ nửa đầu [Start, splitPoint - 1].
        /// Phân đoạn mới gánh nửa sau [splitPoint, oldEnd].
        /// Đảm bảo thread-safe với lock(_lock), không trùng lặp và không bỏ sót bất kỳ byte nào.
        /// </summary>
        public bool TrySplit(int newIndex, long minSplitSize, out Segment newSegment)
        {
            lock (_lock)
            {
                if (Finished)
                {
                    newSegment = null;
                    return false;
                }

                long safeNext = Start + Interlocked.Read(ref _downloaded) + _inFlight;
                long remaining = _end - safeNext + 1;
                if (remaining < minSplitSize || remaining < 2)
                {
                    newSegment = null;
                    return false;
                }

                long half = remaining / 2;
                long splitPoint = safeNext + half;
                long oldEnd = _end;

                // Thu hẹp phân đoạn hiện tại
                _end = splitPoint - 1;

                // Phân đoạn mới đảm nhiệm nửa còn lại
                newSegment = new Segment(newIndex, splitPoint, oldEnd);
                return true;
            }
        }
    }

    public static class SegmentPlanner
    {
        public const int MaxThreads = 16;
        public const long MinSegmentSize = 256 * 1024; // không chia nhỏ hơn 256 KB ban đầu
        public const long MinSplitSize = 512 * 1024;   // 512 KB: ngưỡng tối thiểu để kích hoạt chia đôi động (tránh vi phân mảnh)
        public const int MaxDynamicSegments = 64;      // Giới hạn phân đoạn tối đa để tối ưu tài nguyên

        /// <summary>
        /// Chia totalBytes thành tối đa requestedThreads đoạn gần bằng nhau.
        /// Ví dụ 10 byte, 3 luồng -> [0-3] [4-6] [7-9] (đoạn đầu nhận phần dư).
        /// </summary>
        public static List<Segment> Split(long totalBytes, int requestedThreads)
        {
            if (totalBytes <= 0) throw new ArgumentOutOfRangeException(nameof(totalBytes));

            long bySize = Math.Max(1, totalBytes / MinSegmentSize);
            int threads = (int)Math.Max(1, Math.Min(Math.Min(requestedThreads, MaxThreads), bySize));

            long baseSize = totalBytes / threads;
            long extra = totalBytes % threads;

            var list = new List<Segment>(threads);
            long start = 0;
            for (int i = 0; i < threads; i++)
            {
                long size = baseSize + (i < extra ? 1 : 0);
                list.Add(new Segment(i, start, start + size - 1));
                start += size;
            }
            return list;
        }
    }
}
