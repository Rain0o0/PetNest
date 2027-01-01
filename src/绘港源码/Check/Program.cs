using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Desktop;
using PetNest.Domain;
using PetNest.Infrastructure;

namespace Harbor.Check;

internal sealed class Clock : IPreviewClock, IUnscaledClock
{
    public DateTimeOffset Now { get; private set; } = new(2026, 12, 19, 15, 32, 0, TimeSpan.FromHours(8));
    public long ElapsedMs { get; private set; }
    public long RealMs => ElapsedMs;
    public void Skip(TimeSpan span)
    {
        Now += span;
        ElapsedMs += (long)span.TotalMilliseconds;
    }
}

internal sealed partial class Screen : IDisposable
{
    internal readonly Clock clock = new();
    readonly Store save;
    readonly Companion pet;
    readonly PetWindow avatar;
    readonly Studio panel;
    readonly string folder;
    readonly Settings prefs = new() { Top = false, SkinKey = "builtin" };
    readonly Grid shell;
    readonly ListBox nav;
    readonly StackPanel body;
    static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    internal Screen(string output, bool dark = false, bool demo = true, bool manyTrips = false, bool writeSettings = false, bool defaultLook = false, bool harvest = false)
    {
        int key = 0;
        save = harvest ? HarvestCopy(output,clock) : new Store(":memory:", () => manyTrips ? $"petnest-voyage-{++key:0000}" : "petnest-harbor-20261219");
        folder = Path.GetFullPath(output);
        Directory.CreateDirectory(folder);
        prefs.DarkMode = dark;
        if (defaultLook) prefs.SkinKey = null;
        pet = new Companion(Handbook.Load(), save, clock);
        avatar = new PetWindow(pet, prefs, demo ? null : folder);
        panel = new Studio(pet, avatar, prefs, demo, () => { if (writeSettings) prefs.Save(Path.Combine(folder, "isolated-settings.json")); }, folder);
        shell = Find<Grid>("Shell");
        nav = Find<ListBox>("Nav");
        body = Find<StackPanel>("ContentList");
        CheckHidden();
    }

    internal static void Require(bool condition, string error)
    {
        if (!condition) throw new InvalidOperationException(error);
    }

    T Find<T>(string key) => (T)panel.FindName(key);
    void Field(string name, object? value) => typeof(Studio).GetField(name, Private)!.SetValue(panel, value);
    void Refresh() => typeof(Studio).GetMethod("Render", Private)!.Invoke(panel, [false]);

    void CheckHidden()
    {
        var notice = Find<TextBlock>("Tip").Text;
        Require(!notice.StartsWith("港湾日常暂时") && !notice.StartsWith("潮汐漫游暂时") && !notice.StartsWith("港湾手册暂时") && !notice.StartsWith("清屿暂时") && !notice.StartsWith("晴岚暂时") && !notice.StartsWith("汀桥暂时") && !notice.StartsWith("绘港暂时") && !notice.StartsWith("听潮暂时") && !notice.StartsWith("潮历暂时") && !notice.StartsWith("静港暂时") && !notice.StartsWith("澄湾暂时") && !notice.StartsWith("耳语暂时") && !notice.StartsWith("回声暂时") && !notice.StartsWith("引航暂时") && !notice.StartsWith("泊岸暂时") && !notice.StartsWith("白帆暂时") && !notice.StartsWith("使用指南暂时"), notice);
        foreach (Window w in System.Windows.Application.Current.Windows)
            Require(!w.IsVisible && !w.IsActive && new WindowInteropHelper(w).Handle == IntPtr.Zero, "unexpected native window");
        Require(!avatar.Animator.Active && !avatar.Animator.PendingFrame, "avatar active");
    }

    void Go(int page)
    {
        if (nav.SelectedIndex == page) Refresh(); else nav.SelectedIndex = page;
        Require(nav.SelectedIndex == page && body.Children.Count > 0, "empty panel " + page);
        CheckHidden();
    }

    static IEnumerable<T> All<T>(DependencyObject root)
    {
        if (root is T result) yield return result;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var child in All<T>(VisualTreeHelper.GetChild(root, i)))
                yield return child;
    }

    void Arrange(int width, int height)
    {
        shell.Background = panel.Background;
        var zoom = Workspaces.Zoom(width, height);
        shell.LayoutTransform = new ScaleTransform(zoom, zoom);
        var size = new Size(width, height);
        shell.Measure(size);
        shell.Arrange(new Rect(size));
        shell.UpdateLayout();
        CheckHidden();
    }

    void Picture(string name, int width = 916, int height = 694)
    {
        Arrange(width, height);
        var image = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        image.Render(shell);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var file = File.Create(Path.Combine(folder, name + ".png"));
        encoder.Save(file);
        CheckHidden();
    }

    internal void Inspect()
    {
        var b = pet.Book;
        Console.WriteLine($"panel={panel.Width}x{panel.Height} min={panel.MinWidth}x{panel.MinHeight}");
        foreach (var name in new[] { "PageTitle", "Wallet", "Viewer" })
        {
            for (var child = Find<FrameworkElement>(name); child != null; child = child.Parent as FrameworkElement)
                Console.Write($"{child.Name}({child.GetType().Name}:{Grid.GetRow(child)},{Grid.GetColumn(child)},{DockPanel.GetDock(child)}) → ");
            Console.WriteLine();
        }
        var data = new { b.Skills, b.Courses, b.Jobs, b.People, b.Stock, b.Recipes, b.Routes, pet.Community, pet.State };
        File.WriteAllText(Path.Combine(folder, "book.json"), JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        foreach (int page in new[] { 0, 4, 1, 2, 3, 14, 12, 13, 15, 16 })
        {
            Go(page);
            Picture("page" + page);
            Console.WriteLine($"page={page} items={body.Children.Count} size={body.ActualWidth}x{body.ActualHeight} {string.Join(" ", All<Button>(body).Take(10).Select(x => x.Content))}");
        }
        Go(0);
        Picture("narrow", 690, 540);
    }

    public void Dispose()
    {
        CheckHidden();
        panel.Exit();
        avatar.Close();
        save.Dispose();
    }
}

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        try
        {
            typeof(PetNest.Harbor.HarborPanel).Assembly.GetType("PetNest.Harbor.KeyTone")?.GetProperty("Listen",BindingFlags.Static|BindingFlags.NonPublic)
                ?.SetValue(null,(Action<int,byte[]>)((_,_)=>{}));
            if(args[0]=="bake-companions")return Screen.BakeCharacters(args[1]);
            if (args[0] is "folio-companions" or "folio-companions-dark" or "folio-games" or "folio-games-dark" or "folio-harbor" or "folio-harbor-dark" or "folio-backups" or "folio-workshop" or "folio-workshop-dark" or "folio-frames" or "chime-delivery" or "chime-invite" or "chime-icon" or "chime" or "chime-dark" or "pier-focus" or "pier-market" or "chime-wire" or "chime-wire-dark" or "game-keys" or "hours-native" or "reel-native" or "whisper-native" or "quiet-compare" or "quiet-native" or "quiet-native-dark")
            {
                if (args.Length==2) return Screen.IsolatedProcess(args[0],args[1]);
                Screen.VerifyDesktop(args);
            }
            if (args[0] is "quiet-compare" or "quiet-native" or "quiet-native-dark")
                return Screen.QuietNative(args[1],args[0]);
            if(args[0] is "chime-wire" or "chime-wire-dark") return Screen.LiveNetwork(args[1],args[0].EndsWith("-dark"));
            if(args[0]=="chime-delivery") return Screen.LiveDelivery(args[1]);
            if(args[0] is "folio-companions" or "folio-companions-dark")return Screen.CheckCharacters(args[1],args[0].EndsWith("-dark"));
            if(args[0] is "folio-workshop" or "folio-workshop-dark")return Screen.WorkshopTest(args[1],args[0].EndsWith("-dark"));
            if(args[0] is "folio-games" or "folio-games-dark" or "folio-harbor" or "folio-harbor-dark")return Screen.FolioTimedEvents(args[0],args[1]);
            if(args[0]=="folio-backups")return Screen.BackupTest(args[1]);
            if(args[0]=="chime-icon") return Screen.NativeMark(args[1]);
            if (args[0]=="game-keys") return Screen.NativeKeys(args[1]);
            if (args[0]=="hours-native") return Screen.LiveHours(args[1]);
            if (args[0]=="reel-native") return Screen.NativeReel(args[1]);
            if (args[0] == "whisper-native") return Screen.WhisperNative(args[1]);
            if (args[0] is "quiet-seed" or "quiet-upgrade" or "quiet-reopen")
                return Screen.QuietUpgrade(args[0],args[1]);
            if (args[0] == "logic") return RoundChecks.Test(args[1]);
            if (args[0] == "edition")
            {
                var edition = VersionDepot.Inspect(Path.GetFullPath(args[1]));
                string file(string name) => Path.Combine(Path.GetFullPath(args[1]), name);
                var apphost = System.Diagnostics.FileVersionInfo.GetVersionInfo(file("PetNest.exe"));
                var gui = System.Reflection.AssemblyName.GetAssemblyName(file("PetNest.dll")).Version;
                var manifest = JsonDocument.Parse(File.ReadAllBytes(file("distribution.json"))).RootElement;
                int count = manifest.GetProperty("Files").GetArrayLength();
                Screen.Require(apphost.ProductVersion?.Split('+')[0] == edition.Version && gui?.ToString(3) == edition.Version.Split('-')[0], "version mismatch");
                Console.WriteLine($"PASS VersionDepot.Inspect: {edition.Version}; PetNest.exe={apphost.FileVersion} PetNest.dll={gui}; verified={count} + manifest");
                return 0;
            }
            if (args[0] == "tide-profile") return Screen.TideProfile(args[1]);
            using var noStartup = System.Windows.Threading.Dispatcher.CurrentDispatcher.DisableProcessing();
            var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.InitializeComponent();
            if (args[0]=="badge") return Screen.ExportMark(app,args[1]);
            if (args[0] is "resource-compare" or "resource-check") Screen.ResourceEnvironment(args[1]);
            using var screen = new Screen(args[1], harvest: args[0]=="harvest", defaultLook: args[0] is "resource-compare" or "resource-check", dark: args[0] is "folio-harbor-dark" or "chime-dark" or "gestures-dark" or "fold-dark" or "bench-dark" or "circuit-dark" or "quiet-town-dark" or "quiet-book-dark" or "quiet-forms-dark" or "cove-dark" or "photos-dark" or "money-dark" or "whisper-dark" or "whisper-desk-dark" or "echo-dark" or "input-dark" or "manual-inverse" or "bridge-dark" or "resource-dark", demo: args[0] is not ("chime-invite" or "chime" or "chime-dark" or "gestures" or "gestures-dark" or "bench" or "bench-dark" or "post" or "quiet-town" or "quiet-town-dark" or "quiet-book" or "quiet-book-dark" or "quiet-forms" or "quiet-forms-dark" or "photos" or "photos-dark" or "money" or "money-dark" or "cove-ui" or "cove-dark" or "cove-compare" or "whisper" or "whisper-dark" or "whisper-presets" or "echo" or "echo-dark" or "resource-profile" or "resource-assets" or "input-compare" or "input-check" or "input-dark"), writeSettings: args[0] is "chime-invite" or "chime" or "chime-dark" or "whisper-presets" or "echo" or "echo-dark" or "input-check" or "input-dark" or "bridge-forms" or "resource-check" or "library" or "resource-profile" or "resource-assets", manyTrips: args[0] is "voyages" or "scenic" or "manual" or "manual-inverse" or "continuity");
            switch (args[0])
            {
                case "chime" or "chime-dark": screen.ChimeCheck();break;
                case "chime-invite": screen.CheckInvites();break;
                case "folio-races" or "folio-races-dark": screen.MoreRaces(args[0].EndsWith("-dark"));break;
                
                case "folio-class": screen.CalculationCheck(); break;
                case "lamp-check": screen.LampCheck();break;
                case "beta-depth": screen.BetaDepth();break;
                case "folio-rounds": screen.CurrentSeedCheck();break;
                case "folio-frames": screen.FolioFrameCheck();break;
                case "chime-protocol": screen.ChimeProtocol();break;
                case "pier-work": screen.PierWorkCheck();break;
                case "pier-focus": screen.PierFocusCheck();break;
                case "pier-market": screen.PierMarketCheck();break;
                case "chime-compare": screen.ChimePair();break;
                case "almanac-compare": screen.AlmanacPair(); break;
                case "gestures" or "gestures-dark": screen.HandsOn();break;
                case "fold" or "fold-dark": screen.FoldReader(); break;
                case "bench" or "bench-dark": screen.BenchChecks(); break;
                case "trip-clock": screen.TripClock(); break;
                case "post": screen.PostChecks(); break;
                case "shift-notes": screen.ShiftNotes(); break;
                case "daily-life": screen.LivingWage(); break;
                case "itinerary": screen.CircuitPersistence(); break;
                case "clock-boundaries": screen.ClockBoundaries(); break;
                case "circuit-ui" or "circuit-dark": screen.InspectCircuits(); break;
                case "full-shelf": screen.FullShelf(); break;
                case "season": screen.WholeSeason(); break;
                case "harvest": screen.Harvest(); break;
                case "pilot": screen.TideCourse(); break;
                case "reel": screen.RodSweep(); break;
                case "reel-ui": screen.AngleUI(); break;
                case "chart": screen.Charts(); break;
                case "quiet-town" or "quiet-town-dark": screen.QuietTown(); break;
                case "quiet-signals": screen.QuietSignals(); break;
                case "quiet-forms" or "quiet-forms-dark": screen.QuietForms(); break;
                case "quiet-book" or "quiet-book-dark": screen.QuietBook(); break;
                case "cove-ui" or "cove-dark": screen.CoveUI(); break;
                case "money" or "money-dark": screen.CoveMoney(); break;
                case "photos" or "photos-dark": screen.CovePhotos(); break;
                case "cove-compare": screen.CoveCompare(); break;
                case "whisper-compare": screen.WhisperCompare(); break;
                case "whisper" or "whisper-dark": screen.Whisper(); break;
                case "whisper-survey": screen.WhisperSurvey(); break;
                case "whisper-presets": screen.WhisperPresets(); break;
                case "whisper-life": screen.WhisperLife(); break;
                case "whisper-desk" or "whisper-desk-dark": screen.WhisperDesk(); break;
                case "echo-compare": screen.EchoCompare(); break;
                case "echo" or "echo-dark": screen.Echo(); break;
                case "echo-history": screen.EchoHistory(); break;
                case "echo-voice": screen.EchoVoice(); break;
                case "echo-protocol": screen.EchoProtocol(); break;
                case "input-check" or "input-dark": screen.InputChecks(); break;
                case "input-compare": screen.InputCompare(); break;
                case "resource-assets": screen.ResourceAssets(); break;
                case "resource-compare": screen.ResourceCompare(); break;
                case "resource-check": screen.ResourceChecks(); break;
                case "resource-profile" or "resource-dark": screen.ResourceProfile(); break;
                case "library": screen.LibraryChecks(); break;
                case "sail-routine": screen.SailRoutine(); break;
                case "sail-layout": screen.SailLayout(); break;
                case "sail-actions": screen.SailActions(); break;
                case "sail-compare": screen.SailCompare(); break;
                case "bridge-routes" or "bridge-dark": screen.BridgeRoutes(args[0] == "bridge-dark"); break;
                case "bridge-forms": screen.BridgeForms(); break;
                case "bridge-inspect": screen.BridgeInspect(); break;
                case "bridge-compare": screen.BridgeCompare(); break;
                case "inspect": screen.Inspect(); break;
                case "guide-compare": screen.FieldSurvey(false); break;
                case "isle-survey": screen.IsleSurvey(); break;
                case "isle-agenda": screen.IsleAgenda(); break;
                case "isle-shelf": screen.IsleShelf(); break;
                case "sun-compare": screen.SunCompare(); break;
                case "sun-food": screen.SunFood(); break;
                case "sun-balance": screen.SunBalance(); break;
                case "sun-events": screen.SunEvents(); break;
                case "sun-wire": screen.SunWire(); break;
                case "sun-budget": screen.SunBudget(); break;
                case "sun-chat": screen.SunChat(); break;
                case "sun-ui": screen.SunUi(); break;
                case "inventory": screen.FieldSurvey(true); break;
                case "manual" or "manual-inverse": screen.ManualChecks(); break;
                case "conditions": screen.ContextChecks(); break;
                case "guidance": screen.GuidanceChecks(); break;
                case "continuity": screen.ContinuityChecks(); break;
                case "delivery": screen.DeliveryChecks(); break;
                case "orders": screen.CommissionChecks(); break;
                case "challenges": screen.ChallengesCheck(); break;
                case "exams": screen.ExamsCheck(); break;
                case "shifts": screen.CompareShifts(); break;
                case "materials": screen.MaterialsCheck(); break;
                case "scenic": screen.ScenicCheck(); break;
                case "local": screen.LocalServices(); break;
                case "agenda": screen.PersonalAgenda(); break;
                case "bank": screen.BankCheck(); break;
                case "market": screen.MarketCheck(); break;
                case "compare": screen.Compare(); break;
                case "tide-compare": screen.TideCompare(); break;
                case "economy": screen.TideEconomy(); break;
                case "voyages": screen.TideRoutes(); break;
                case "surfaces": screen.Surfaces(); break;
                case "seminars": screen.FieldSchool(); break;
                case "dock": screen.DockPuzzle(); break;
                case "timed": screen.TimeTrials(); break;
                case "play": screen.Playthrough(); break;
                case "learn": screen.School(); break;
                case "life": screen.Living(); break;
                case "room": screen.RoomTest(); break;
                case "persistence": Screen.Persistence(args[1]); break;
                case "layout": screen.Layout(); break;
                case "paths": screen.Paths(); break;
                default: throw new ArgumentException("unknown check " + args[0]);
            }
            Console.WriteLine("PASS: HWND=0, no activation, built-in skin, memory-only store");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }
}
