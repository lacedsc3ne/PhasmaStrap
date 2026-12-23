using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PhasmaStrap.UI
{
    public static class RoundedCorners
    {
        public static readonly DependencyProperty SizeProperty = DependencyProperty.RegisterAttached(
            "Size", typeof(double), typeof(RoundedCorners), new PropertyMetadata(0.0, OnSizeChanged));

        public static double GetSize(DependencyObject d) => (double)d.GetValue(SizeProperty);

        public static void SetSize(DependencyObject d, double value) => d.SetValue(SizeProperty, value);

        private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            double radius = (double)e.NewValue;

            if (d is Border border)
            {
                border.CornerRadius = new CornerRadius(radius);

                if (!border.ClipToBounds)
                    return;
            }
            else if (d is Control control)
            {
                control.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
                return;
            }

            if (d is not FrameworkElement element)
                return;

            element.SizeChanged -= Element_SizeChanged;

            if (radius > 0)
            {
                element.SizeChanged += Element_SizeChanged;
                Update(element);
            }
            else
            {
                element.ClearValue(UIElement.ClipProperty);
            }
        }

        private static void Element_SizeChanged(object sender, SizeChangedEventArgs e) => Update((FrameworkElement)sender);

        private static void Update(FrameworkElement element)
        {
            double w = element.ActualWidth, h = element.ActualHeight;

            if (w <= 0 || h <= 0)
                return;

            double r = Math.Min(GetSize(element), Math.Min(w, h) / 2);
            var geometry = new RectangleGeometry(new Rect(0, 0, w, h), r, r);
            geometry.Freeze();
            element.Clip = geometry;
        }
    }
}
