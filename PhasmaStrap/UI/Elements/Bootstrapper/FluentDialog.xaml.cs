using PhasmaStrap.UI.Elements.Bootstrapper.Base;
using PhasmaStrap.UI.ViewModels.Bootstrapper;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Threading;

namespace PhasmaStrap.UI.Elements.Bootstrapper
{
    public partial class FluentDialog : IBootstrapperDialog
    {
        private readonly FluentDialogViewModel _viewModel;

        public PhasmaStrap.Bootstrapper? Bootstrapper { get; set; }

        private bool _isClosing;

        protected override bool UseDefaultEntranceAnimation => false;

        #region UI Elements
        public string Message
        {
            get => _viewModel.Message;
            set
            {
                _viewModel.Message = value;
                _viewModel.OnPropertyChanged(nameof(_viewModel.Message));
                Dispatcher.BeginInvoke(() => AddDetail(value));
            }
        }

        public ProgressBarStyle ProgressStyle
        {
            get => _viewModel.ProgressIndeterminate ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
            set
            {
                _viewModel.ProgressIndeterminate = (value == ProgressBarStyle.Marquee);
                _viewModel.OnPropertyChanged(nameof(_viewModel.ProgressIndeterminate));
                _viewModel.OnPropertyChanged(nameof(_viewModel.ProgressText));
            }
        }

        public int ProgressMaximum
        {
            get => _viewModel.ProgressMaximum;
            set
            {
                _viewModel.ProgressMaximum = value;
                _viewModel.OnPropertyChanged(nameof(_viewModel.ProgressMaximum));
            }
        }

        public int ProgressValue
        {
            get => _viewModel.ProgressValue;
            set
            {
                _viewModel.ProgressValue = value;
                _viewModel.OnPropertyChanged(nameof(_viewModel.ProgressValue));
                _viewModel.OnPropertyChanged(nameof(_viewModel.ProgressText));
            }
        }

        public TaskbarItemProgressState TaskbarProgressState
        {
            get => _viewModel.TaskbarProgressState;
            set
            {
                _viewModel.TaskbarProgressState = value;
                _viewModel.OnPropertyChanged(nameof(_viewModel.TaskbarProgressState));
            }
        }

        public double TaskbarProgressValue
        {
            get => _viewModel.TaskbarProgressValue;
            set
            {
                _viewModel.TaskbarProgressValue = value;
                _viewModel.OnPropertyChanged(nameof(_viewModel.TaskbarProgressValue));
            }
        }

        public bool CancelEnabled
        {
            get => _viewModel.CancelEnabled;
            set
            {
                _viewModel.CancelEnabled = value;

                _viewModel.OnPropertyChanged(nameof(_viewModel.CancelButtonVisibility));
                _viewModel.OnPropertyChanged(nameof(_viewModel.CancelEnabled));
            }
        }
        #endregion

        public FluentDialog(bool aero)
        {
            InitializeComponent();

            _viewModel = new FluentDialogViewModel(this, aero);
            DataContext = _viewModel;
            Title = App.Settings.Prop.BootstrapperTitle;
            Icon = App.Settings.Prop.BootstrapperIcon.GetIcon().GetImageSource();

            if (aero)
                AllowsTransparency = true;
        }

        private void UiWindow_Closing(object sender, CancelEventArgs e)
        {
            if (!_isClosing)
                Bootstrapper?.Cancel();
        }

        private void FluentDialog_Loaded(object sender, RoutedEventArgs e)
        {
            ((Storyboard)Resources["WindowEntrance"]).Begin(this);
        }

        #region Details
        private const double ClosedHeight = 264;
        private const double OpenHeight = 430;
        private const int MaxDetails = 6;
        private const uint SwpNoZOrder = 0x0004;
        private const uint SwpNoActivate = 0x0010;

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

        public record DetailLine(string Text, string Time);

        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly List<DetailLine> _details = new();

        private void AddDetail(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || (_details.Count > 0 && _details[^1].Text == text))
                return;

            _details.Add(new DetailLine(text, $"{_clock.Elapsed.TotalSeconds:0.0} s"));
            if (_details.Count > MaxDetails)
                _details.RemoveAt(0);

            DetailsList.ItemsSource = _details.ToArray();
        }

        private void DetailsButton_Click(object sender, RoutedEventArgs e)
        {
            bool open = DetailsPanel.Visibility != Visibility.Visible;
            DetailsPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            DetailsButton.Content = open ? "Hide details" : "Show details";

            double height = open ? OpenHeight : ClosedHeight;
            double top = Math.Max(SystemParameters.WorkArea.Top, Top - (height - ActualHeight) / 2);
            DpiScale dpi = VisualTreeHelper.GetDpi(this);

            SetWindowPos(new System.Windows.Interop.WindowInteropHelper(this).Handle, IntPtr.Zero,
                (int)Math.Round(Left * dpi.DpiScaleX), (int)Math.Round(top * dpi.DpiScaleY),
                (int)Math.Round(ActualWidth * dpi.DpiScaleX), (int)Math.Round(height * dpi.DpiScaleY), SwpNoZOrder | SwpNoActivate);
        }
        #endregion

        public void SetGame(string name) => Dispatcher.BeginInvoke(() =>
        {
            _viewModel.Game = name;
            _viewModel.OnPropertyChanged(nameof(_viewModel.Game));
        });

        public void SetDownload(long done, long total)
        {
            _viewModel.DownloadText = total > 0 ? $"{done / 1048576} of {Math.Max(1, total / 1048576)} MB" : "";
            _viewModel.OnPropertyChanged(nameof(_viewModel.ProgressText));
        }

        #region IBootstrapperDialog Methods
        public void ShowBootstrapper() => this.ShowDialog();

        public void CloseBootstrapper()
        {
            _isClosing = true;
            Dispatcher.BeginInvoke(this.Close);
        }

        public void ShowSuccess(string message, Action? callback) => BaseFunctions.ShowSuccess(message, callback);
        #endregion
    }
}
