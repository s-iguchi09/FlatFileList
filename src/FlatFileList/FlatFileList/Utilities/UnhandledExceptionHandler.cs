using Microsoft.Extensions.Logging;
using System.Windows;
using System.Windows.Threading;

namespace FlatFileList.Utilities
{
    /// <summary>
    /// 未処理の例外を受け止め、記録と利用者への通知を行う。
    /// UI スレッドの例外は記録して利用者へ通知し、アプリケーションを続行させる。
    /// 待たれずに失敗した Task の例外と、Dispatcher を経由しない例外は記録だけを行う。
    /// </summary>
    public class UnhandledExceptionHandler
    {
        /// <summary>例外の記録先。</summary>
        private readonly ILogger<UnhandledExceptionHandler> _logger;

        /// <summary>
        /// インスタンスを初期化する。
        /// </summary>
        /// <param name="logger">例外の記録先。</param>
        public UnhandledExceptionHandler(ILogger<UnhandledExceptionHandler> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// 未処理の例外を受け止めるハンドラを登録する。
        /// </summary>
        /// <param name="application">UI スレッドの例外を受け止める対象のアプリケーション。</param>
        public void Register(Application application)
        {
            application.DispatcherUnhandledException += OnDispatcherUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        }

        /// <summary>
        /// メインの Dispatcher が受け止めた例外を記録し、利用者へ通知する。Handled を立ててアプリケーションを続行させる。
        /// </summary>
        /// <param name="sender">イベントの発生元。</param>
        /// <param name="e">例外の情報。</param>
        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            _logger.LogError(e.Exception, "UI スレッドで未処理の例外が発生しました。");
            MessageBox.Show(
                $"予期しないエラーが発生しました。動作がおかしい場合は、アプリを再起動してください。{Environment.NewLine}{Environment.NewLine}{e.Exception.Message}",
                "UnhandledException",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            e.Handled = true;
        }

        /// <summary>
        /// 待たれずに失敗した Task の例外を記録し、観測済みにする。GC の後で呼ばれるため、発生からは遅れる。
        /// </summary>
        /// <param name="sender">イベントの発生元。</param>
        /// <param name="e">例外の情報。</param>
        private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            _logger.LogError(e.Exception, "待たれずに失敗した Task の例外を検出しました。");
            e.SetObserved();
        }

        /// <summary>
        /// Dispatcher を経由しない例外と、Handled を立てなかった UI スレッドの例外を記録する。
        /// ここに来た時点でプロセスの終了は止められないため、UI は出さずに記録だけを行う。
        /// </summary>
        /// <param name="sender">イベントの発生元。</param>
        /// <param name="e">例外の情報。</param>
        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            _logger.LogCritical(e.ExceptionObject as Exception, "未処理の例外が発生しました。(IsTerminating: {IsTerminating})", e.IsTerminating);
        }
    }
}
