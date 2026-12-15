using FlatFileList.Datas;
using FlatFileList.Interfaces;
using FlatFileList.Utilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;

namespace FlatFileList;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// アプリケーション全体のサービス(ユーザー設定・ViewModel・ウィンドウ)を保持する汎用ホスト。
    /// </summary>
    private readonly IHost _host;

    /// <summary>
    /// アプリケーションを初期化する。ユーザー設定ファイルを構成に読み込み、各サービスを登録した汎用ホストを構築する。
    /// 設定ファイルが壊れている・値を変換できない場合は読み込まず、既定値で起動する。
    /// </summary>
    public App()
    {
        var builder = Host.CreateApplicationBuilder();

        // ユーザー設定は設定ファイルの内容だけから束縛する(環境変数など、ホスト既定の構成の値を混ぜない)
        var userSettingsStore = new UserSettingsStore();
        var userSettingsConfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(userSettingsStore.LoadFile())
            .Build();

        builder.Services.Configure<UserSettings>(userSettingsConfiguration.GetSection(UserSettings.SectionName));
        builder.Services.AddSingleton<IUserSettingsStore>(userSettingsStore);
        builder.Services.AddSingleton<MainWindowViewModel>();
        builder.Services.AddSingleton<MainWindow>();

        _host = builder.Build();
    }

    /// <summary>
    /// アプリケーション起動時の処理。UI要素の言語を現在のカルチャに合わせて設定し、ホストを開始してメインウィンドウを表示した後、
    /// 未処理の例外を受け止めるハンドラを登録する。
    /// </summary>
    /// <param name="e">起動イベントの引数。</param>
    protected override void OnStartup(StartupEventArgs e)
    {
        FrameworkElement.LanguageProperty.OverrideMetadata(
          typeof(FrameworkElement),
            new FrameworkPropertyMetadata(
              XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        base.OnStartup(e);

        _host.Start();
        _host.Services.GetRequiredService<MainWindow>().Show();

        //NOTE:メインウィンドウを表示してから登録する。起動途中の例外まで握りつぶすと、ウィンドウの無いプロセスが残るため。
        RegisterUnhandledExceptionHandlers();
    }

    /// <summary>
    /// 未処理の例外を受け止めるハンドラを登録する。
    /// UI スレッドの例外は記録して利用者へ通知し、アプリケーションを続行させる。
    /// 待たれずに失敗した Task の例外と、Dispatcher を経由しない例外は記録だけを行う。
    /// </summary>
    private void RegisterUnhandledExceptionHandlers()
    {
        var logger = _host.Services.GetRequiredService<ILogger<App>>();

        // メインの Dispatcher が受け止めた例外。Handled を立てればアプリケーションは続行する。
        DispatcherUnhandledException += (_, args) =>
        {
            logger.LogError(args.Exception, "UI スレッドで未処理の例外が発生しました。");
            MessageBox.Show(
                $"予期しないエラーが発生しました。動作がおかしい場合は、アプリを再起動してください。{Environment.NewLine}{Environment.NewLine}{args.Exception.Message}",
                "UnhandledException",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        // 待たれずに失敗した Task の例外。GC の後で呼ばれるため、発生からは遅れる。
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            logger.LogError(args.Exception, "待たれずに失敗した Task の例外を検出しました。");
            args.SetObserved();
        };

        // Dispatcher を経由しない例外と、Handled を立てなかった UI スレッドの例外。
        // ここに来た時点でプロセスの終了は止められないため、UI は出さずに記録だけを行う。
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            logger.LogCritical(args.ExceptionObject as Exception, "未処理の例外が発生しました。(IsTerminating: {IsTerminating})", args.IsTerminating);
    }

    /// <summary>
    /// アプリケーション終了時の処理。ホストを停止し、登録済みサービス(ViewModel など)を破棄する。
    /// </summary>
    /// <param name="e">終了イベントの引数。</param>
    protected override void OnExit(ExitEventArgs e)
    {
        using (_host)
        {
            _host.StopAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
        }

        base.OnExit(e);
    }
}
