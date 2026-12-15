using FlatFileList.Interfaces;
using System.Windows;

namespace FlatFileList.Utilities
{
    /// <summary>
    /// 未処理の例外が発生したことを、メッセージボックスで利用者へ通知する。
    /// 例外の後にアプリケーションの状態が正しい保証は無いため、再起動を促す文言にする。
    /// </summary>
    public class MessageBoxUnhandledExceptionNotifier : IUnhandledExceptionNotifier
    {
        /// <summary>
        /// 未処理の例外が発生したことを、メッセージボックスで利用者へ通知する。
        /// </summary>
        /// <param name="exception">発生した例外。</param>
        public void Notify(Exception exception)
        {
            MessageBox.Show(
                $"予期しないエラーが発生しました。動作がおかしい場合は、アプリを再起動してください。{Environment.NewLine}{Environment.NewLine}{exception.Message}",
                "UnhandledException",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
