using Avalonia.Interactivity;
using CommandTimer.Core.Utilities;
using CommandTimer.Core.Utilities.ExtensionMethods;
using System.Linq;

namespace CommandTimer.Desktop.Views;

public partial class MainWindow : Window {

    private bool _shouldAddDefaults;

    public MainWindow() {
        ServiceProvider.Set<IShowToolTip>(RegisterCustomToolTip());
        ServiceProvider.Set<IAskTheUser>(new AskTheUserForMe());
        ServiceProvider.Set<IDefaultTimerCollection>(new DefaultTimers_Simple(SystemInteraction.Platform.Get()));
        var passwordManager = new PasswordManager(ServiceProvider.Get<ISerializer>(), [
                new PasswordRule_MinimumCharacters(4),
            ]);
        ServiceProvider.Set<IPasswordValidation>(passwordManager);
        ServiceProvider.Set<IPasswordFormatValidation>(passwordManager);

        InitializeComponent();

        bool terms = StartupDisclaimer.HaveShownTerms();
        if (terms is false) {
            _ = StartupDisclaimer.Create().Show(MainWindowLayout);
            _shouldAddDefaults = true;
        }

        ServiceProvider.Get<ILibraryManager>().CurrentLibraryChanged += LibraryManager_CurrentLibraryChanged;
    }

    protected override void OnLoaded(RoutedEventArgs e) {
        base.OnLoaded(e);

        ClientAreaExtendedToSystemChromeSpace.Height = this.WindowDecorationMargin.Top;

        if (_shouldAddDefaults) {
            _shouldAddDefaults = false;
            AddDefaultTimers();
        }
    }

    private CustomTipTimer RegisterCustomToolTip() {
        var view = new CustomToolTip();
        return new CustomTipTimer(this, view, configureOnShow, 1400);

        void configureOnShow(string tooltip, IShowToolTipProperties properties) {
            view.PART_TextPresenter.Text = tooltip;
            view.PART_BorderBackground.Background = properties.Background;
            view.Placement = properties.Reference.Placement;
            view.PlacementAnchor = properties.Reference.PlacementAnchor;
            view.VerticalOffset = properties.Reference.VerticalOffset;
            view.HorizontalOffset = properties.Reference.HorizontalOffset;
        }
    }

    /// <summary>
    /// Populate the 'Default' library with platform-specific starter timers
    /// when it is empty (first launch or manually re-created).
    /// </summary>
    private static void AddDefaultTimers() {
        var libraryManager = ServiceProvider.Get<ILibraryManager>();
        var library = libraryManager.GetLibrary(Settings.Keys.DefaultLibrary);
        library.Load();

        if (library.CommandTimers.Any()) return;

        ServiceProvider.Get<IDefaultTimerCollection>().Timers
                       .ForEach(timer => library.AddToLibrary(timer));

        libraryManager.SetCurrent(Settings.Keys.DefaultLibrary);
    }

    /// <summary>
    /// When a library named 'Default' is switched to and is empty, populate it with defaults.
    /// Handles the case where a user manually creates a 'Default' library from the UI.
    /// </summary>
    private static void LibraryManager_CurrentLibraryChanged(object? sender, CommandTimerLibrary library) {
        if (library.LibraryName != Settings.Keys.DefaultLibrary) return;
        if (library.CommandTimers.Any()) return;

        AddDefaultTimers();
    }
}


