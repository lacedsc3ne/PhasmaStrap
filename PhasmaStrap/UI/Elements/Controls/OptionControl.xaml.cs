using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace PhasmaStrap.UI.Elements.Controls
{
    [ContentProperty(nameof(InnerContent))]
    public partial class OptionControl : UserControl
    {
        public static readonly DependencyProperty HeaderProperty =
            DependencyProperty.Register(nameof(Header), typeof(string), typeof(OptionControl));

        public static readonly DependencyProperty DescriptionProperty =
            DependencyProperty.Register(nameof(Description), typeof(string), typeof(OptionControl));

        public static readonly DependencyProperty HelpLinkProperty =
            DependencyProperty.Register(nameof(HelpLink), typeof(string), typeof(OptionControl));

        public static readonly DependencyProperty InnerContentProperty =
            DependencyProperty.Register(nameof(InnerContent), typeof(object), typeof(OptionControl));

        public string Header
        {
            get { return (string)GetValue(HeaderProperty); }
            set { SetValue(HeaderProperty, value); }
        }

        public string Description
        {
            get { return (string)GetValue(DescriptionProperty); }
            set { SetValue(DescriptionProperty, value); }
        }

        public string HelpLink
        {
            get { return (string)GetValue(HelpLinkProperty); }
            set { SetValue(HelpLinkProperty, value); }
        }

        public object InnerContent
        {
            get { return GetValue(InnerContentProperty); }
            set { SetValue(InnerContentProperty, value); }
        }

        public static readonly DependencyProperty FlatProperty =
            DependencyProperty.Register(nameof(Flat), typeof(bool), typeof(OptionControl), new PropertyMetadata(false));

        public bool Flat
        {
            get { return (bool)GetValue(FlatProperty); }
            set { SetValue(FlatProperty, value); }
        }

        public static readonly DependencyProperty IsChangedProperty =
            DependencyProperty.Register(nameof(IsChanged), typeof(bool), typeof(OptionControl), new PropertyMetadata(false));

        public bool IsChanged
        {
            get { return (bool)GetValue(IsChangedProperty); }
            set { SetValue(IsChangedProperty, value); }
        }

        private bool _isFilteredOut;

        public bool IsFilteredOut
        {
            get => _isFilteredOut;
            set
            {
                if (_isFilteredOut == value)
                    return;

                _isFilteredOut = value;
                CoerceValue(VisibilityProperty);
            }
        }

        private bool _flatExplicitlySet;

        static OptionControl()
        {
            VisibilityProperty.OverrideMetadata(typeof(OptionControl), new FrameworkPropertyMetadata(Visibility.Visible, null,
                (d, value) => ((OptionControl)d)._isFilteredOut ? Visibility.Collapsed : value));

            EventManager.RegisterClassHandler(typeof(OptionControl), MouseRightButtonUpEvent,
                new MouseButtonEventHandler(global::PhasmaStrap.UI.Elements.Settings.SettingRowMenu.OnRowRightClick));
            EventManager.RegisterClassHandler(typeof(OptionControl), PreviewMouseLeftButtonDownEvent,
                new MouseButtonEventHandler(global::PhasmaStrap.UI.Elements.Settings.SettingRowMenu.OnRowClick));
        }

        public OptionControl()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_flatExplicitlySet || ReadLocalValue(FlatProperty) != DependencyProperty.UnsetValue)
            {
                _flatExplicitlySet = true;
                return;
            }

            DependencyObject? parent = VisualTreeHelper.GetParent(this);
            while (parent is not null)
            {
                if (parent is Wpf.Ui.Controls.CardExpander || parent is Wpf.Ui.Controls.Card || parent is Expander || parent is SettingsCard)
                {
                    Flat = true;
                    return;
                }

                if (parent is Page)
                {
                    Loaded -= OnLoaded;
                    return;
                }

                parent = VisualTreeHelper.GetParent(parent);
            }
        }
    }
}
