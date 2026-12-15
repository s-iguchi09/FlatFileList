namespace FlatFileList.Interfaces
{
    /// <summary>
    /// 未処理の例外が発生したことを利用者へ通知するためのインターフェイス。
    /// 例外の記録(<see cref="Utilities.UnhandledExceptionHandler"/>)と通知の方法を分けるために使う。
    /// </summary>
    public interface IUnhandledExceptionNotifier
    {
        /// <summary>
        /// 未処理の例外が発生したことを利用者へ通知する。
        /// </summary>
        /// <param name="exception">発生した例外。</param>
        void Notify(Exception exception);
    }
}
