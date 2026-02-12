using System;

namespace BackupTool.Models
{
    /// <summary>
    /// 백업 작업 실행 정보를 저장하는 모델
    /// </summary>
    public class BackupJob
    {
        /// <summary>
        /// 백업 작업 ID
        /// </summary>
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// 백업 시작 시간
        /// </summary>
        public DateTime StartTime { get; set; }

        /// <summary>
        /// 백업 종료 시간
        /// </summary>
        public DateTime? EndTime { get; set; }

        /// <summary>
        /// 백업 상태
        /// </summary>
        public BackupStatus Status { get; set; } = BackupStatus.Pending;

        /// <summary>
        /// 생성된 백업 파일 경로
        /// </summary>
        public string BackupFilePath { get; set; } = string.Empty;

        /// <summary>
        /// Google Drive 파일 ID (업로드 완료 시)
        /// </summary>
        public string GoogleDriveFileId { get; set; } = string.Empty;

        /// <summary>
        /// 에러 메시지 (실패 시)
        /// </summary>
        public string ErrorMessage { get; set; } = string.Empty;

        /// <summary>
        /// 백업된 폴더 수
        /// </summary>
        public int FolderCount { get; set; }

        /// <summary>
        /// 백업 파일 크기 (바이트)
        /// </summary>
        public long FileSize { get; set; }
    }

    /// <summary>
    /// 백업 작업 상태
    /// </summary>
    public enum BackupStatus
    {
        /// <summary>
        /// 대기 중
        /// </summary>
        Pending,

        /// <summary>
        /// 실행 중
        /// </summary>
        Running,

        /// <summary>
        /// 압축 중
        /// </summary>
        Compressing,

        /// <summary>
        /// 업로드 중
        /// </summary>
        Uploading,

        /// <summary>
        /// 성공
        /// </summary>
        Completed,

        /// <summary>
        /// 실패
        /// </summary>
        Failed
    }
}
