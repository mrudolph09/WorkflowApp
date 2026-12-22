using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Workflow.Models;
using Workflow.Services;
using Workflow.Terminal;
using Workflow.Tests.Fakes;
using Workflow.ViewModels;
using Workflow.Views;

namespace Workflow.Tests;

/// <summary>
/// WF_CHALLENGE spec 9.4: the review-mode switch on a real, shown <see cref="TaskTabView"/>. It
/// saves three screenshots (Review, Challenge with seven indicators, locked) and asserts each state.
/// </summary>
/// <remarks>
/// <para>
/// It needs the interactive desktop, so <c>verify.ps1</c> V2 always excludes
/// <c>Category=DesktopUi</c>. A Workflow desktop job runs it with
/// <c>dotnet test Workflow.Tests --no-build --filter Category=DesktopUi</c> and points
/// <c>WF_UI_EVIDENCE</c> at a fresh attempt folder (evidence rule D15).
/// </para>
/// <para>
/// The terminal never attaches a WebView2 (decisions D-021, A-005). The tab's
/// <see cref="TerminalViewModel"/> gets <see cref="UnavailableWebViewEnvironment"/>, whose failure
/// <see cref="TerminalViewModel.AttachAsync"/> already handles before it calls
/// <c>EnsureCoreWebView2Async</c>. So the test never touches the running application's profile
/// under <c>%LOCALAPPDATA%\Workflow\WebView2</c> and starts no browser process.
/// </para>
/// </remarks>
[Trait("Category", "DesktopUi")]
public sealed class ReviewModeSwitchDesktopTests
{
    private const string SwitchAutomationId = "ReviewModeSwitch";
    private static readonly TimeSpan AttachDeadline = TimeSpan.FromSeconds(10);

    /// <summary>Shows the tab, flips the switch through UI Automation and locks it by a running phase.</summary>
    [StaFact]
    public void Switch_OnTheRealView_ShowsBothModesAndTheLock()
    {
        // Arrange
        EnsureApplicationResources();

        var root = Path.Combine(Path.GetTempPath(), "wf-ui-desktop-test");
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }

        Directory.CreateDirectory(root);

        var evidence = Environment.GetEnvironmentVariable("WF_UI_EVIDENCE");
        if (string.IsNullOrWhiteSpace(evidence))
        {
            evidence = Path.Combine(Path.GetTempPath(), "wf-ui-evidence");
        }

        Directory.CreateDirectory(evidence);

        var vm = CreateViewModel(root);
        var view = new TaskTabView { DataContext = vm };
        var window = new Window
        {
            Width = 1400,
            Height = 900,
            Content = view,
            ShowInTaskbar = false,
            Background = Application.Current?.TryFindResource("MaterialDesignPaper") as Brush ?? Brushes.White,
        };
        window.SetResourceReference(TextElement.ForegroundProperty, "MaterialDesignBody");

        try
        {
            window.Show();
            Pump();
            WaitForTerminalAttachToEnd(vm.Terminal);

            var toggle = FindDescendants<ToggleButton>(view)
                .Single(t => string.Equals(AutomationProperties.GetAutomationId(t), SwitchAutomationId, StringComparison.Ordinal));

            // Act/Assert 1: Review mode, five indicators.
            Assert.False(vm.Terminal.IsTerminalAvailable);
            Assert.False(toggle.IsChecked);
            Assert.True(toggle.IsEnabled);
            Assert.False(vm.IsChallengeMode);
            Assert.Equal(5, vm.Phases.Count);
            Assert.Equal(5, FindDescendants<PhaseIndicatorView>(view).Count());
            Capture(window, evidence, "1-review.png");

            // Act/Assert 2: the switch flipped as a user would, through its automation peer.
            var toggleProvider = (IToggleProvider)new ToggleButtonAutomationPeer(toggle).GetPattern(PatternInterface.Toggle);
            toggleProvider.Toggle();
            Pump();

            Assert.True(toggle.IsChecked);
            Assert.True(vm.IsChallengeMode);
            Assert.Equal(7, vm.Phases.Count);
            var indicators = FindDescendants<PhaseIndicatorView>(view).ToList();
            Assert.Equal(7, indicators.Count);
            Assert.Equal("Rekonstruktion", Assert.IsType<PhaseIndicatorViewModel>(indicators[1].DataContext).DisplayName);
            Assert.Contains(
                FindDescendants<TextBlock>(indicators[1]),
                t => string.Equals(t.Text, "Rekonstruktion", StringComparison.Ordinal));
            Capture(window, evidence, "2-challenge.png");

            // Act/Assert 3: a running phase after Spezifikation locks the switch group.
            vm.ApplyProgress(new PhaseProgress(WorkflowPhase.Reconstruction, PhaseStatus.Active));
            Pump();

            Assert.False(vm.IsReviewModeEditable);
            Assert.False(toggle.IsEnabled);
            Assert.True(toggle.IsChecked);
            Capture(window, evidence, "3-locked.png");

            foreach (var name in new[] { "1-review.png", "2-challenge.png", "3-locked.png" })
            {
                var file = new FileInfo(Path.Combine(evidence, name));
                Assert.True(file.Exists, $"missing screenshot {file.FullName}");
                Assert.True(file.Length > 1024, $"screenshot {file.FullName} has only {file.Length} bytes");
            }
        }
        finally
        {
            window.Close();
            vm.Dispose();
            Directory.Delete(root, recursive: true);
        }
    }

    // Same form as ShippedMarkupLoadTests.EnsureApplicationResources, which is private there.
    private static void EnsureApplicationResources()
    {
        if (Application.Current is not null)
        {
            return;
        }

        var app = new App();
        app.InitializeComponent();
    }

    // Built like TaskTabViewModelTests.Create, except for the terminal's WebView2 environment (A-005).
    // CA2000: ownership of the TerminalViewModel passes into the returned TaskTabViewModel, whose
    // Dispose() disposes it; the test disposes the tab in its finally block.
#pragma warning disable CA2000
    private static TaskTabViewModel CreateViewModel(string root)
    {
        var terminal = new TerminalViewModel(
            new UnavailableWebViewEnvironment(),
            new ConPtySessionFactory(),
            Dispatcher.CurrentDispatcher);

        return new TaskTabViewModel(
            new TaskFolderService(),
            new IdleOrchestrator(),
            new SettingsService(Path.Combine(root, "settings.json")),
            new FakeTaskStateStore(),
            new StubDirectoryPicker(),
            terminal,
            folderDebounce: TimeSpan.Zero,
            []);
    }
#pragma warning restore CA2000

    private static void Pump() =>
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    // TerminalView.OnLoaded starts AttachAsync; it ends in the InvalidOperationException branch,
    // which sets TerminalErrorMessage. Pumping until then keeps a late continuation out of the
    // screenshots and out of the next test.
    private static void WaitForTerminalAttachToEnd(TerminalViewModel terminal)
    {
        var clock = Stopwatch.StartNew();
        while (terminal.TerminalErrorMessage is null && clock.Elapsed < AttachDeadline)
        {
            Thread.Sleep(20);
            Pump();
        }

        Assert.NotNull(terminal.TerminalErrorMessage);
    }

    private static void Capture(Window window, string directory, string name)
    {
        var content = (FrameworkElement)window.Content;
        var dpi = VisualTreeHelper.GetDpi(content);
        var width = content.ActualWidth;
        var height = content.ActualHeight;

        // The window background is drawn first: the view itself is transparent.
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            var bounds = new Rect(0, 0, width, height);
            context.DrawRectangle(window.Background, null, bounds);
            // An absolute viewbox maps the view 1:1; the default would stretch its descendant
            // bounds (shadows, overflow) into the rectangle and scale the screenshot.
            var brush = new VisualBrush(content) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = bounds };
            context.DrawRectangle(brush, null, bounds);
        }

        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(width * dpi.DpiScaleX),
            (int)Math.Ceiling(height * dpi.DpiScaleY),
            dpi.PixelsPerInchX,
            dpi.PixelsPerInchY,
            PixelFormats.Pbgra32);
        bitmap.Render(visual);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(Path.Combine(directory, name));
        encoder.Save(stream);
    }

    private static IEnumerable<T> FindDescendants<T>(DependencyObject parent)
        where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var descendant in FindDescendants<T>(child))
            {
                yield return descendant;
            }
        }
    }

    /// <summary>
    /// A WebView2 environment that is never created: <see cref="TerminalViewModel.AttachAsync"/>
    /// treats the exception as "terminal not available" and never touches a WebView2 profile.
    /// </summary>
    private sealed class UnavailableWebViewEnvironment : IWebViewEnvironmentProvider
    {
        public Task<CoreWebView2Environment> GetAsync() =>
            Task.FromException<CoreWebView2Environment>(
                new InvalidOperationException("Terminal-Attach im DesktopUi-Test abgeschaltet (A-005)."));
    }

    private sealed class IdleOrchestrator : IWorkflowOrchestrator
    {
        public Task RunAsync(WorkflowRunRequest request, CancellationToken cancellationToken) =>
            Task.Delay(Timeout.Infinite, cancellationToken);
    }

    private sealed class StubDirectoryPicker : IDirectoryPickerService
    {
        public string? PickDirectory(string? initialDirectory, string title = IDirectoryPickerService.DefaultTitle) => null;
    }
}
