using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;

namespace WindowsFormsApp.Download
{
    /// <summary>
    /// Bộ điều phối Lập lịch Tải về & Hẹn giờ Tắt máy / Ngủ:
    /// - Theo dõi thời gian thực để kích hoạt hàng đợi tải vào giờ đã hẹn (ví dụ: 01:00 AM).
    /// - Quản lý đồng hồ đếm ngược (60s) trước khi Tắt máy hoặc Ngủ sau khi tải xong.
    /// - Hỗ trợ hủy bỏ đếm ngược kịp thời theo thao tác của người dùng.
    /// </summary>
    public sealed class DownloadScheduler : IDisposable
    {
        private ScheduleSettings _settings;
        private readonly System.Threading.Timer _scheduleTimer;
        private readonly System.Threading.Timer _countdownTimer;
        private readonly Func<DateTime> _clock;
        private readonly Action<ScheduleSettings> _onPersist;
        private readonly object _lock = new object();

        private string _lastTriggerKey = "";
        private bool _isCountingDown = false;
        private int _remainingSeconds = 0;
        private string _currentAction = "none";
        private bool _disposed = false;

        public event Action SchedulerTriggered;
        public event Action<string, int> CountdownTick;
        public event Action<string> CountdownFinished;
        public event Action CountdownCancelled;

        public DownloadScheduler(ScheduleSettings settings)
            : this(settings, null, null, startTimers: true)
        {
        }

        public DownloadScheduler(ScheduleSettings settings, Func<DateTime> clock, Action<ScheduleSettings> onPersist, bool startTimers = true)
        {
            _settings = settings ?? new ScheduleSettings();
            if (string.IsNullOrWhiteSpace(_settings.MissedSchedulePolicy))
                _settings.MissedSchedulePolicy = "skip";
            _lastTriggerKey = _settings.LastTriggeredKey ?? "";
            _clock = clock ?? (() => DateTime.Now);
            _onPersist = onPersist;

            int schedDue = startTimers ? 1000 : Timeout.Infinite;
            int schedPeriod = startTimers ? 1000 : Timeout.Infinite;
            _scheduleTimer = new System.Threading.Timer(OnScheduleCheck, null, schedDue, schedPeriod);
            _countdownTimer = new System.Threading.Timer(OnCountdownStep, null, Timeout.Infinite, Timeout.Infinite);
        }

        public ScheduleSettings Settings
        {
            get { lock (_lock) return _settings; }
        }

        public bool IsCountingDown
        {
            get { lock (_lock) return _isCountingDown; }
        }

        public int RemainingSeconds
        {
            get { lock (_lock) return _remainingSeconds; }
        }

        public string CurrentAction
        {
            get { lock (_lock) return _currentAction; }
        }

        public void UpdateSettings(ScheduleSettings settings)
        {
            lock (_lock)
            {
                string oldStart = (_settings?.StartTime ?? "").Trim();
                var next = settings ?? new ScheduleSettings();
                if (string.IsNullOrWhiteSpace(next.MissedSchedulePolicy))
                    next.MissedSchedulePolicy = "skip";

                string newStart = (next.StartTime ?? "").Trim();
                if (!string.Equals(oldStart, newStart, StringComparison.OrdinalIgnoreCase))
                {
                    // Đổi giờ hẹn -> cho phép chạy lại ở khung giờ mới trong cùng ngày
                    _lastTriggerKey = "";
                    next.LastTriggeredKey = "";
                }
                else if (string.IsNullOrEmpty(next.LastTriggeredKey))
                {
                    // Giữ lại dấu vết đã kích hoạt nếu StartTime không đổi
                    next.LastTriggeredKey = _lastTriggerKey;
                }
                else
                {
                    _lastTriggerKey = next.LastTriggeredKey;
                }

                _settings = next;
            }
        }

        /// <summary>
        /// Kích hoạt lịch ngay lập tức (phục vụ nút test hoặc người dùng muốn chạy ngay danh sách hàng đợi).
        /// </summary>
        public void TriggerNow()
        {
            try
            {
                SchedulerTriggered?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[Scheduler] TriggerNow error: " + ex.Message);
            }
        }

        /// <summary>
        /// Bắt đầu quy trình đếm ngược thực hiện tác vụ nguồn (Shutdown hoặc Sleep).
        /// </summary>
        public void StartCountdown(string action, int seconds = 60)
        {
            if (string.Equals(action, "none", StringComparison.OrdinalIgnoreCase)) return;

            lock (_lock)
            {
                if (_isCountingDown) return;

                _isCountingDown = true;
                _currentAction = action.ToLowerInvariant();
                _remainingSeconds = Math.Max(5, seconds);

                // Nếu là lệnh shutdown, gọi ngay shutdown.exe của Windows kèm timeout để Windows đồng bộ
                if (_currentAction == "shutdown")
                {
                    PowerManagementHelper.ScheduleShutdown(_remainingSeconds, "DUT Download Accelerator: Đã tải xong danh sách hàng đợi. Máy tính sẽ tắt sau ít phút.");
                }

                _countdownTimer.Change(1000, 1000);
            }

            CountdownTick?.Invoke(_currentAction, _remainingSeconds);
        }

        /// <summary>
        /// Người dùng nhấn hủy đếm ngược trong giao diện.
        /// </summary>
        public void CancelCountdown()
        {
            bool wasCounting;
            string prevAction;

            lock (_lock)
            {
                wasCounting = _isCountingDown;
                prevAction = _currentAction;

                _countdownTimer.Change(Timeout.Infinite, Timeout.Infinite);
                _isCountingDown = false;
                _currentAction = "none";
                _remainingSeconds = 0;
            }

            if (wasCounting)
            {
                if (prevAction == "shutdown")
                {
                    PowerManagementHelper.CancelShutdown();
                }

                CountdownCancelled?.Invoke();
            }
        }

        /// <summary>
        /// Thực thi lệnh nguồn ngay lập tức (bỏ qua thời gian đếm ngược còn lại).
        /// </summary>
        public void ExecuteNow()
        {
            string action;
            lock (_lock)
            {
                if (!_isCountingDown) return;
                action = _currentAction;
                _countdownTimer.Change(Timeout.Infinite, Timeout.Infinite);
                _isCountingDown = false;
                _currentAction = "none";
                _remainingSeconds = 0;
            }

            if (action == "shutdown")
            {
                PowerManagementHelper.ScheduleShutdown(1, "DUT Download Accelerator: Tắt máy tính ngay.");
            }
            else if (action == "sleep")
            {
                PowerManagementHelper.SleepSystem();
            }

            CountdownFinished?.Invoke(action);
        }

        public bool CheckNow()
        {
            if (_disposed) return false;

            try
            {
                ScheduleSettings cfg;
                bool shouldTrigger = false;
                string triggerKey = null;
                string logInfo = null;

                lock (_lock)
                {
                    cfg = _settings;
                    if (cfg == null || !cfg.Enabled || string.IsNullOrWhiteSpace(cfg.StartTime))
                        return false;

                    string startStr = cfg.StartTime.Trim();
                    if (!TimeSpan.TryParseExact(startStr, @"hh\:mm", CultureInfo.InvariantCulture, out TimeSpan schedTs) &&
                        !TimeSpan.TryParseExact(startStr, @"h\:mm", CultureInfo.InvariantCulture, out schedTs))
                    {
                        return false;
                    }

                    DateTime now = _clock();
                    string formattedHm = schedTs.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
                    string todayKey = $"{now:yyyy-MM-dd}_{formattedHm}";

                    bool isExactMinute = (now.Hour == schedTs.Hours && now.Minute == schedTs.Minutes);
                    bool isPastToday = (now.TimeOfDay > schedTs && !isExactMinute);
                    bool allowCatchUp = string.Equals(cfg.MissedSchedulePolicy, "catchup", StringComparison.OrdinalIgnoreCase);

                    if ((isExactMinute || (isPastToday && allowCatchUp)) && _lastTriggerKey != todayKey)
                    {
                        _lastTriggerKey = todayKey;
                        cfg.LastTriggeredKey = todayKey;
                        triggerKey = todayKey;
                        shouldTrigger = true;
                        logInfo = isExactMinute
                            ? $"[Scheduler] Đã đến giờ hẹn: {formattedHm}. Kích hoạt hàng đợi tải..."
                            : $"[Scheduler] Chạy bù lịch quá hạn: {formattedHm} (lúc {now:HH:mm}). Kích hoạt hàng đợi tải...";
                    }
                }

                if (shouldTrigger)
                {
                    try
                    {
                        if (_onPersist != null)
                        {
                            _onPersist(cfg);
                        }
                        else
                        {
                            PersistToSettingsManager(triggerKey);
                        }
                    }
                    catch (Exception pEx)
                    {
                        Debug.WriteLine("[Scheduler] Persist trigger key error: " + pEx.Message);
                    }

                    Debug.WriteLine(logInfo);
                    SchedulerTriggered?.Invoke();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[Scheduler] CheckNow error: " + ex.Message);
            }

            return false;
        }

        private static void PersistToSettingsManager(string triggerKey)
        {
            var cur = SettingsManager.Current;
            if (cur == null) return;
            if (cur.Schedule == null) cur.Schedule = new ScheduleSettings();
            cur.Schedule.LastTriggeredKey = triggerKey ?? "";
            SettingsManager.Save(cur);
        }

        private void OnScheduleCheck(object state)
        {
            CheckNow();
        }

        private void OnCountdownStep(object state)
        {
            if (_disposed) return;

            int remaining;
            string action;

            lock (_lock)
            {
                if (!_isCountingDown) return;

                _remainingSeconds--;
                remaining = _remainingSeconds;
                action = _currentAction;

                if (remaining <= 0)
                {
                    _countdownTimer.Change(Timeout.Infinite, Timeout.Infinite);
                    _isCountingDown = false;
                    _currentAction = "none";
                }
            }

            if (remaining > 0)
            {
                CountdownTick?.Invoke(action, remaining);
            }
            else
            {
                // Hết giờ đếm ngược
                if (action == "sleep")
                {
                    PowerManagementHelper.SleepSystem();
                }
                // Nếu là shutdown thì shutdown.exe đã được Windows hẹn giờ chạy tại thời điểm 0s.
                CountdownFinished?.Invoke(action);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_isCountingDown && _currentAction == "shutdown")
            {
                PowerManagementHelper.CancelShutdown();
            }
            try { _scheduleTimer.Dispose(); } catch { }
            try { _countdownTimer.Dispose(); } catch { }
        }
    }
}
