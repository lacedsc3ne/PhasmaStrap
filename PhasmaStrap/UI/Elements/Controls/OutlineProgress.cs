using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PhasmaStrap.UI.Elements.Controls
{
    public class OutlineProgress : FrameworkElement
    {
        private const double SweepLength = 0.22;

        public static readonly DependencyProperty ValueProperty = Register<double>(nameof(Value), 0d, OnProgressChanged);
        public static readonly DependencyProperty MaximumProperty = Register<double>(nameof(Maximum), 0d, OnProgressChanged);
        public static readonly DependencyProperty IsIndeterminateProperty = Register<bool>(nameof(IsIndeterminate), false, OnProgressChanged);
        public static readonly DependencyProperty StrokeProperty = Register<Brush?>(nameof(Stroke), null, null);
        public static readonly DependencyProperty TrackProperty = Register<Brush?>(nameof(Track), null, null);
        public static readonly DependencyProperty ThicknessProperty = Register<double>(nameof(Thickness), 3d, null);
        public static readonly DependencyProperty CornerRadiusProperty = Register<double>(nameof(CornerRadius), 8d, null);

        private static readonly DependencyProperty ShownProperty = Register<double>("Shown", 0d, null);
        private static readonly DependencyProperty TurnProperty = Register<double>("Turn", 0d, null);

        private static DependencyProperty Register<T>(string name, T value, PropertyChangedCallback? changed) =>
            DependencyProperty.Register(name, typeof(T), typeof(OutlineProgress), new FrameworkPropertyMetadata(value, FrameworkPropertyMetadataOptions.AffectsRender, changed));

        public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
        public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
        public bool IsIndeterminate { get => (bool)GetValue(IsIndeterminateProperty); set => SetValue(IsIndeterminateProperty, value); }
        public Brush? Stroke { get => (Brush?)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
        public Brush? Track { get => (Brush?)GetValue(TrackProperty); set => SetValue(TrackProperty, value); }
        public double Thickness { get => (double)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }
        public double CornerRadius { get => (double)GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }

        public OutlineProgress()
        {
            IsHitTestVisible = false;
            Loaded += (_, _) => Update();
            Unloaded += (_, _) => BeginAnimation(TurnProperty, null);
        }

        private static void OnProgressChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var bar = (OutlineProgress)d;
            if (bar.IsLoaded)
                bar.Update();
        }

        private void Update()
        {
            if (IsIndeterminate)
            {
                BeginAnimation(TurnProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(2.4)) { RepeatBehavior = RepeatBehavior.Forever });
                return;
            }

            BeginAnimation(TurnProperty, null);
            double target = Maximum > 0 ? Math.Clamp(Value / Maximum, 0, 1) : 0;
            BeginAnimation(ShownProperty, new DoubleAnimation(target, TimeSpan.FromMilliseconds(160)));
        }

        protected override void OnRender(DrawingContext dc)
        {
            double t = Thickness, w = ActualWidth - t, h = ActualHeight - t;
            if (w <= 0 || h <= 0 || t <= 0)
                return;

            double r = Math.Clamp(CornerRadius - t / 2, 0, Math.Min(w, h) / 2);
            var rect = new Rect(t / 2, t / 2, w, h);

            if (Track is not null)
                dc.DrawRoundedRectangle(null, new Pen(Track, t), rect, r, r);

            if (Stroke is null)
                return;

            double part = IsIndeterminate ? SweepLength : (double)GetValue(ShownProperty);
            if (part <= 0)
                return;

            if (part >= 1)
            {
                dc.DrawRoundedRectangle(null, new Pen(Stroke, t), rect, r, r);
                return;
            }

            double length = (2 * (w + h - 4 * r) + 2 * Math.PI * r) / t;
            double offset = IsIndeterminate ? -(double)GetValue(TurnProperty) * length : 0;
            var pen = new Pen(Stroke, t) { DashCap = PenLineCap.Flat, DashStyle = new DashStyle(new[] { part * length, (1 - part) * length }, offset) };
            dc.DrawGeometry(null, pen, Outline(rect, r));
        }

        private static Geometry Outline(Rect b, double r)
        {
            var size = new Size(r, r);
            var geometry = new StreamGeometry();
            using (StreamGeometryContext c = geometry.Open())
            {
                c.BeginFigure(new Point(b.Left + r, b.Top), false, true);
                c.LineTo(new Point(b.Right - r, b.Top), true, true);
                c.ArcTo(new Point(b.Right, b.Top + r), size, 0, false, SweepDirection.Clockwise, true, true);
                c.LineTo(new Point(b.Right, b.Bottom - r), true, true);
                c.ArcTo(new Point(b.Right - r, b.Bottom), size, 0, false, SweepDirection.Clockwise, true, true);
                c.LineTo(new Point(b.Left + r, b.Bottom), true, true);
                c.ArcTo(new Point(b.Left, b.Bottom - r), size, 0, false, SweepDirection.Clockwise, true, true);
                c.LineTo(new Point(b.Left, b.Top + r), true, true);
                c.ArcTo(new Point(b.Left + r, b.Top), size, 0, false, SweepDirection.Clockwise, true, true);
            }
            geometry.Freeze();
            return geometry;
        }
    }
}
