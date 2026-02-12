using System;
using BackupTool.Models;

namespace BackupTool.Services
{
    /// <summary>
    /// 자동 백업 스케줄링을 처리하는 서비스
    /// </summary>
    public class SchedulerService
    {
        private System.Threading.Timer? _timer;
        private BackupConfiguration? _config;
        private Action? _backupAction;

        /// <summary>
        /// 스케줄러 상태 변경 이벤트
        /// </summary>
        public event EventHandler<string>? StatusChanged;

        /// <summary>
        /// 다음 백업 시간 변경 이벤트
        /// </summary>
        public event EventHandler<DateTime>? NextRunTimeChanged;

        /// <summary>
        /// 스케줄러가 실행 중인지 여부
        /// </summary>
        public bool IsRunning => _timer != null;

        /// <summary>
        /// 다음 백업 예정 시간
        /// </summary>
        public DateTime? NextRunTime { get; private set; }

        /// <summary>
        /// 스케줄러를 시작합니다
        /// </summary>
        /// <param name="config">백업 설정</param>
        /// <param name="backupAction">실행할 백업 작업</param>
        public void StartScheduler(BackupConfiguration config, Action backupAction)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            if (backupAction == null)
                throw new ArgumentNullException(nameof(backupAction));

            if (!config.EnableAutoBackup)
            {
                ReportStatus("자동 백업이 비활성화되어 있습니다.");
                return;
            }

            _config = config;
            _backupAction = backupAction;

            // 기존 타이머 정지
            StopScheduler();

            // 다음 실행 시간 계산
            DateTime nextRun = CalculateNextRunTime(config);
            NextRunTime = nextRun;
            NextRunTimeChanged?.Invoke(this, nextRun);

            TimeSpan delay = nextRun - DateTime.Now;

            // 음수 딜레이는 0으로 처리 (즉시 실행)
            if (delay.TotalMilliseconds < 0)
                delay = TimeSpan.Zero;

            ReportStatus($"다음 백업 예정: {nextRun:yyyy-MM-dd HH:mm:ss}");

            // 타이머 설정 (일회성)
            _timer = new System.Threading.Timer(OnTimerElapsed, null, delay, System.Threading.Timeout.InfiniteTimeSpan);
        }

        /// <summary>
        /// 스케줄러를 정지합니다
        /// </summary>
        public void StopScheduler()
        {
            if (_timer != null)
            {
                _timer.Dispose();
                _timer = null;
                ReportStatus("스케줄러가 정지되었습니다.");
            }

            NextRunTime = null;
        }

        /// <summary>
        /// 타이머 이벤트 핸들러
        /// </summary>
        private void OnTimerElapsed(object? state)
        {
            try
            {
                ReportStatus("예약된 백업 실행 중...");
                _backupAction?.Invoke();
            }
            catch (Exception ex)
            {
                ReportStatus($"예약 백업 실행 중 오류: {ex.Message}");
            }
            finally
            {
                // 다음 실행 시간 계산 및 타이머 재설정
                if (_config != null && _config.EnableAutoBackup)
                {
                    DateTime nextRun = CalculateNextRunTime(_config);
                    NextRunTime = nextRun;
                    NextRunTimeChanged?.Invoke(this, nextRun);

                    TimeSpan delay = nextRun - DateTime.Now;
                    
                    if (delay.TotalMilliseconds > 0)
                    {
                        _timer?.Change(delay, System.Threading.Timeout.InfiniteTimeSpan);
                        ReportStatus($"다음 백업 예정: {nextRun:yyyy-MM-dd HH:mm:ss}");
                    }
                }
            }
        }

        /// <summary>
        /// 설정에 따라 다음 백업 실행 시간을 계산합니다
        /// </summary>
        private DateTime CalculateNextRunTime(BackupConfiguration config)
        {
            DateTime now = DateTime.Now;
            DateTime nextRun = DateTime.Today.Add(config.BackupTime);

            // 오늘의 예정 시간이 이미 지났으면 내일로
            if (nextRun <= now)
            {
                nextRun = nextRun.AddDays(1);
            }

            switch (config.BackupFrequency?.ToLower())
            {
                case "daily":
                    // 매일 실행 - 이미 계산됨
                    break;

                case "weekly":
                    // 주간 실행 - 지정된 요일까지
                    while ((int)nextRun.DayOfWeek != config.DayOfWeek)
                    {
                        nextRun = nextRun.AddDays(1);
                    }
                    break;

                case "monthly":
                    // 월간 실행 - 지정된 날짜
                    int targetDay = Math.Min(config.DayOfMonth, DateTime.DaysInMonth(now.Year, now.Month));
                    nextRun = new DateTime(now.Year, now.Month, targetDay).Add(config.BackupTime);

                    // 이번 달의 지정 날짜가 이미 지났으면 다음 달로
                    if (nextRun <= now)
                    {
                        DateTime nextMonth = now.AddMonths(1);
                        targetDay = Math.Min(config.DayOfMonth, DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month));
                        nextRun = new DateTime(nextMonth.Year, nextMonth.Month, targetDay).Add(config.BackupTime);
                    }
                    break;

                default:
                    // 기본값: 매일
                    break;
            }

            return nextRun;
        }

        /// <summary>
        /// 상태 메시지를 보고합니다
        /// </summary>
        private void ReportStatus(string message)
        {
            StatusChanged?.Invoke(this, message);
        }

        /// <summary>
        /// 리소스 정리
        /// </summary>
        public void Dispose()
        {
            StopScheduler();
        }
    }
}
