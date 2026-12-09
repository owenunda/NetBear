using System.Runtime.InteropServices;
using static NetBear.Native;

namespace NetBear;

internal sealed unsafe class TrayIcon : IDisposable
{
    const string GitHubUrl = "https://github.com/owenunda/NetBear";
    const uint TrayCallback = WM_APP + 1;
    const nuint SampleTimerId = 1, FrameTimerId = 2;
    const nuint CmdAutostart = 1, CmdGitHub = 2, CmdExit = 3, CmdMetricBase = 10, CmdLanguageBase = 20; // base + (int)Metric / (int)Language

    // El WndProc es estático (requisito de UnmanagedCallersOnly); solo hay una instancia por proceso.
    static TrayIcon? s_instance;
    static readonly uint s_taskbarCreated = RegisterWindowMessageW("TaskbarCreated");

    readonly nint _hwnd;
    Metric _metric = Settings.LoadMetric();
    IMeter _meter;
    readonly Dictionary<string[], nint> _icons = new(ReferenceEqualityComparer.Instance);
    readonly int _iconSize = GetSystemMetrics(SM_CXSMICON);
    bool _lightTaskbar = Theme.IsTaskbarLight();
    BearState _state;
    int _frame, _frameMs;
    string _speedText = "";

    public TrayIcon()
    {
        s_instance = this;
        Text.Current = Settings.LoadLanguage();
        _meter = Meters.Create(_metric);
        nint instance = GetModuleHandleW(null);
        fixed (char* name = "NetBear")
        {
            var wc = new WNDCLASSEXW
            {
                cbSize = (uint)sizeof(WNDCLASSEXW),
                lpfnWndProc = &WndProc,
                hInstance = instance,
                lpszClassName = name,
            };
            RegisterClassExW(&wc);
            // Ventana normal que nunca se muestra: las de solo mensajes no reciben TaskbarCreated ni WM_SETTINGCHANGE.
            _hwnd = CreateWindowExW(0, name, name, 0, 0, 0, 0, 0, 0, 0, instance, 0);
        }

        Refresh();
        Notify(NIM_ADD);
        SetTimer(_hwnd, SampleTimerId, 1000, 0);
    }

    public void Run()
    {
        MSG msg;
        while (GetMessageW(&msg, 0, 0, 0) > 0)
        {
            TranslateMessage(&msg);
            DispatchMessageW(&msg);
        }
    }

    public void Dispose()
    {
        ClearIcons();
        _meter.Dispose();
    }

    void ClearIcons()
    {
        foreach (nint icon in _icons.Values) DestroyIcon(icon);
        _icons.Clear();
    }

    void Refresh()
    {
        var reading = _meter.Read();
        if (reading.Pace.State != _state) _frame = 0;
        _state = reading.Pace.State;
        _speedText = reading.Text;

        int ms = BearAnimator.GetFrameIntervalMs(reading.Pace);
        if (ms != _frameMs)
        {
            _frameMs = ms;
            SetTimer(_hwnd, FrameTimerId, (uint)ms, 0); // reemplaza el timer anterior con el mismo id
        }
    }

    void Notify(uint message)
    {
        var frames = Sprites.For(_state);
        var frame = frames[_frame % frames.Length];
        if (!_icons.TryGetValue(frame, out nint icon))
        {
            icon = IconRenderer.Create(frame, Sprites.Palette(_lightTaskbar), _iconSize);
            if (icon == 0) return; // no se cachea: se conserva el icono anterior
            _icons[frame] = icon;
        }

        var data = new NOTIFYICONDATAW
        {
            cbSize = (uint)sizeof(NOTIFYICONDATAW),
            hWnd = _hwnd,
            uID = 1,
            uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP,
            uCallbackMessage = TrayCallback,
            hIcon = icon,
        };
        string tip = "NetBear · " + Meters.Label(_metric) + "\n" + _speedText;
        tip.AsSpan(0, Math.Min(tip.Length, 127)).CopyTo(new Span<char>(data.szTip, 128));
        // Si el NIM_ADD inicial falla (shell aún no listo al iniciar sesión), el siguiente tick de 1 s lo reintenta.
        if (!Shell_NotifyIconW(message, &data) && message == NIM_MODIFY) Shell_NotifyIconW(NIM_ADD, &data);
    }

    void RemoveIcon()
    {
        var data = new NOTIFYICONDATAW { cbSize = (uint)sizeof(NOTIFYICONDATAW), hWnd = _hwnd, uID = 1 };
        Shell_NotifyIconW(NIM_DELETE, &data);
    }

    void ReloadTheme()
    {
        bool light = Theme.IsTaskbarLight();
        if (light == _lightTaskbar) return;
        _lightTaskbar = light;
        ClearIcons(); // los iconos cacheados usan la paleta anterior
        Notify(NIM_MODIFY);
    }

    void SelectMetric(Metric metric)
    {
        if (metric == _metric) return;
        _meter.Dispose();
        _metric = metric;
        _meter = Meters.Create(metric);
        try { Settings.SaveMetric(metric); }
        catch (Exception) { } // se usa igual en esta sesión, solo no se recuerda
        Refresh();
        Notify(NIM_MODIFY);
    }

    void SelectLanguage(Language language)
    {
        if (language == Text.Current) return;
        Text.Current = language;
        try { Settings.SaveLanguage(language); }
        catch (Exception) { } // se usa igual en esta sesión, solo no se recuerda
        Refresh(); // el texto del tooltip cambia de idioma
        Notify(NIM_MODIFY);
    }

    void ShowMenu()
    {
        nint menu = CreatePopupMenu();
        AppendMenuW(menu, MF_STRING | MF_GRAYED, 0, _speedText);
        AppendMenuW(menu, MF_SEPARATOR, 0, null);
        nint metrics = CreatePopupMenu(); // DestroyMenu del menú principal también destruye este
        foreach (var metric in Meters.All)
            AppendMenuW(metrics, MF_STRING | MFT_RADIOCHECK | (metric == _metric ? MF_CHECKED : 0),
                CmdMetricBase + (nuint)metric, Meters.Label(metric));
        AppendMenuW(menu, MF_POPUP, (nuint)metrics, Text.RunsBy);
        nint languages = CreatePopupMenu();
        foreach (var language in (Language[])[Language.Spanish, Language.English])
            AppendMenuW(languages, MF_STRING | MFT_RADIOCHECK | (language == Text.Current ? MF_CHECKED : 0),
                CmdLanguageBase + (nuint)language, Text.NativeName(language));
        AppendMenuW(menu, MF_POPUP, (nuint)languages, Text.LanguageMenu);
        if (Autostart.IsPackaged)
            AppendMenuW(menu, MF_STRING, CmdAutostart, Text.StartWithWindows + "…");
        else
            AppendMenuW(menu, MF_STRING | (Autostart.IsEnabled() ? MF_CHECKED : 0), CmdAutostart, Text.StartWithWindows);
        AppendMenuW(menu, MF_STRING, CmdGitHub, Text.GitHub);
        AppendMenuW(menu, MF_STRING, CmdExit, Text.Exit);

        GetCursorPos(out POINT point);
        SetForegroundWindow(_hwnd); // sin esto el menú no se cierra al hacer clic afuera
        nuint command = (nuint)TrackPopupMenu(menu, TPM_RETURNCMD | TPM_RIGHTBUTTON | TPM_NONOTIFY, point.X, point.Y, 0, _hwnd, 0);
        PostMessageW(_hwnd, WM_NULL, 0, 0);
        DestroyMenu(menu);

        switch (command)
        {
            case CmdAutostart when Autostart.IsPackaged:
                ShellExecuteW(0, "open", "ms-settings:startupapps", null, null, SW_SHOWNORMAL);
                break;
            case CmdAutostart:
                try { Autostart.Set(!Autostart.IsEnabled()); }
                catch (Exception) { } // el estado queda como estaba
                break;
            case >= CmdMetricBase and < CmdMetricBase + 4:
                SelectMetric((Metric)(command - CmdMetricBase));
                break;
            case >= CmdLanguageBase and < CmdLanguageBase + 2:
                SelectLanguage((Language)(command - CmdLanguageBase));
                break;
            case CmdGitHub: ShellExecuteW(0, "open", GitHubUrl, null, null, SW_SHOWNORMAL); break;
            case CmdExit: DestroyWindow(_hwnd); break;
        }
    }

    [UnmanagedCallersOnly]
    static nint WndProc(nint hwnd, uint msg, nint wParam, nint lParam)
    {
        // Durante CreateWindowExW todavía no hay _hwnd asignado: esos mensajes van al manejo por defecto.
        if (s_instance is { } self && self._hwnd == hwnd)
        {
            // Una excepción que escapa de un UnmanagedCallersOnly mata el proceso: se traga.
            try
            {
                switch (msg)
                {
                    case WM_TIMER when (nuint)wParam == SampleTimerId:
                        self.Refresh();
                        self.Notify(NIM_MODIFY);
                        return 0;
                    case WM_TIMER when (nuint)wParam == FrameTimerId:
                        self._frame = (self._frame + 1) % 60; // 60 = mcm de 2, 12 y 5 cuadros
                        self.Notify(NIM_MODIFY);
                        return 0;
                    case TrayCallback when (uint)(lParam & 0xFFFF) == WM_RBUTTONUP:
                        self.ShowMenu();
                        return 0;
                    case WM_SETTINGCHANGE when lParam != 0 && new string((char*)lParam) == "ImmersiveColorSet":
                        self.ReloadTheme();
                        return 0;
                    case WM_ENDSESSION when wParam != 0: // Restart Manager (instalador) pide cerrar
                        DestroyWindow(hwnd);
                        return 0;
                    case WM_DESTROY:
                        self.RemoveIcon();
                        PostQuitMessage(0);
                        return 0;
                }
                if (msg == s_taskbarCreated) // el Explorador se reinició: hay que volver a agregar el icono
                {
                    self.Notify(NIM_ADD);
                    return 0;
                }
            }
            catch (Exception)
            {
                return 0;
            }
        }
        return DefWindowProcW(hwnd, msg, wParam, lParam);
    }
}
