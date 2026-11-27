using System.Diagnostics;
using System.Text;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.WinForms;

static class Program
{
    private static string _logDirectory = Path.Combine(AppContext.BaseDirectory, "logs");

    /// <summary>
    /// Điểm vào chính của ứng dụng WinForms kèm Global Exception Handler cho mọi luồng UI &amp; non-UI.
    /// </summary>
    [STAThread]
    static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += OnUiThreadException;
        AppDomain.CurrentDomain.UnhandledException += OnNonUiUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        ApplicationConfiguration.Initialize();

        try
        {
            using CompositionRoot compositionRoot = CompositionRoot.Build();
            _logDirectory = Path.IsPathRooted(compositionRoot.Config.LogDirectory)
                ? compositionRoot.Config.LogDirectory
                : Path.Combine(AppContext.BaseDirectory, compositionRoot.Config.LogDirectory);

            while (true)
            {
                using var loginForm = compositionRoot.CreateLoginForm();
                if (loginForm.ShowDialog() != DialogResult.OK || !compositionRoot.UserContext.IsAuthenticated)
                {
                    break;
                }

                using var mainShell = compositionRoot.CreateMainShell();
                Application.Run(mainShell);

                if (!mainShell.LogoutRequested)
                {
                    break;
                }

                // Đảm bảo dọn sạch phiên người dùng & số liệu phiên cũ trước khi đăng nhập vai trò tiếp theo
                compositionRoot.UserContext.Clear();
                compositionRoot.DashboardMetricsObserver.ResetSessionMetrics();
            }
        }
        catch (Exception ex)
        {
            HandleGlobalException(ex, "Startup", isTerminating: true);
        }
    }

    private static void OnUiThreadException(object sender, ThreadExceptionEventArgs e)
    {
        HandleGlobalException(e.Exception, "UIThread", isTerminating: false);
    }

    private static void OnNonUiUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        Exception exception = e.ExceptionObject as Exception
            ?? new InvalidOperationException($"Lỗi không xác định từ tiến trình nền: {e.ExceptionObject}");

        HandleGlobalException(exception, "AppDomain", isTerminating: e.IsTerminating);
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Exception flattened = e.Exception.Flatten();
        string? logPath = TryWriteErrorLog(flattened, "UnobservedTask");
        Trace.TraceError($"[UnobservedTask] {flattened.Message} (Log: {logPath ?? "N/A"})");
        e.SetObserved();
    }

    /// <summary>
    /// Xử lý ngoại lệ tập trung: phân biệt rõ PharmacyDomainException (cảnh báo nghiệp vụ thân thiện)
    /// với lỗi hạ tầng/hệ thống (ghi nhật ký chi tiết và thông báo an toàn cho người dùng).
    /// </summary>
    private static void HandleGlobalException(Exception exception, string source, bool isTerminating)
    {
        if (exception is PharmacyDomainException domainEx)
        {
            ShowDomainExceptionMessage(domainEx, source);
            return;
        }

        string? logFilePath = TryWriteErrorLog(exception, source);
        string logHint = string.IsNullOrWhiteSpace(logFilePath)
            ? "Không thể ghi tệp nhật ký lỗi (xem Debug/Trace output)."
            : $"Chi tiết kỹ thuật đã được ghi tại:\n{logFilePath}";

        string message = isTerminating
            ? $"Ứng dụng gặp sự cố nghiêm trọng và không thể tiếp tục.\n\n{logHint}"
            : $"Đã xảy ra lỗi hệ thống ngoài ý muốn. Thao tác vừa thực hiện không thành công.\n\n{logHint}";

        MessageBox.Show(
            message,
            "Lỗi hệ thống — Quản lý Nhà thuốc",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    private static void ShowDomainExceptionMessage(PharmacyDomainException domainEx, string source)
    {
        (string title, MessageBoxIcon icon, bool shouldLog) = domainEx switch
        {
            UnauthorizedAccessDomainException => ("Từ chối truy cập (Phân quyền RBAC)", MessageBoxIcon.Stop, true),
            ValidationDomainException => ("Dữ liệu nhập không hợp lệ", MessageBoxIcon.Warning, false),
            AllergyConflictException => ("Cảnh báo dị ứng hoạt chất (BR07)", MessageBoxIcon.Warning, false),
            InsufficientStockException => ("Không đủ tồn kho khả dụng (FEFO)", MessageBoxIcon.Warning, false),
            InvalidStateTransitionException => ("Trạng thái chứng từ không hợp lệ", MessageBoxIcon.Warning, false),
            DataAccessException => ("Lỗi kết nối / Cơ sở dữ liệu", MessageBoxIcon.Error, true),
            _ => ("Cảnh báo nghiệp vụ", MessageBoxIcon.Warning, false)
        };

        string message = $"[{domainEx.ErrorCode}] {domainEx.Message}";

        if (shouldLog)
        {
            string? logFilePath = TryWriteErrorLog(domainEx, source);
            if (domainEx is DataAccessException && !string.IsNullOrWhiteSpace(logFilePath))
            {
                message += $"\n\nNhật ký kỹ thuật: {logFilePath}";
            }
        }

        MessageBox.Show(message, title, MessageBoxButtons.OK, icon);
    }

    private static string? TryWriteErrorLog(Exception exception, string source)
    {
        try
        {
            Directory.CreateDirectory(_logDirectory);
            string logFilePath = Path.Combine(_logDirectory, $"error_{DateTime.Now:yyyyMMdd}.log");

            var builder = new StringBuilder();
            builder.AppendLine("======================================================================");
            builder.AppendLine($"Timestamp : {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}");
            builder.AppendLine($"Source    : {source}");
            builder.AppendLine($"Type      : {exception.GetType().FullName}");
            builder.AppendLine($"Message   : {exception.Message}");
            builder.AppendLine("StackTrace:");
            builder.AppendLine(exception.StackTrace ?? "(no stack trace)");

            Exception? inner = exception.InnerException;
            int depth = 1;
            while (inner is not null)
            {
                builder.AppendLine($"--- InnerException #{depth} ({inner.GetType().FullName}) ---");
                builder.AppendLine(inner.Message);
                builder.AppendLine(inner.StackTrace ?? "(no stack trace)");
                inner = inner.InnerException;
                depth++;
            }

            File.AppendAllText(logFilePath, builder.ToString(), Encoding.UTF8);
            return logFilePath;
        }
        catch (IOException ioEx)
        {
            Trace.TraceError($"[GlobalExceptionHandler] Lỗi IO khi ghi log: {ioEx.Message}");
            return null;
        }
        catch (UnauthorizedAccessException authEx)
        {
            Trace.TraceError($"[GlobalExceptionHandler] Thiếu quyền ghi log tại '{_logDirectory}': {authEx.Message}");
            return null;
        }
    }
}
