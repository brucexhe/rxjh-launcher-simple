namespace RxjhSimpleLauncher;

internal sealed class LauncherConfig
{
    public string ClientRoot { get; set; } = "";
    public string ServerHost { get; set; } = "192.168.200.168";
    public int LoginPort { get; set; } = 1320;
    public string ExtraArguments { get; set; } = "-k 192198425 -t 28665689 mydll.dll,rxmjwd.dll,bosskey.dll,Xwin.dll";
}
