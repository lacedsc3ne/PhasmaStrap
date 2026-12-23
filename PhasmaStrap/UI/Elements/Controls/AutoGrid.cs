using System.Windows;
using System.Windows.Controls;

namespace PhasmaStrap.UI.Elements.Controls
{
    public sealed class AutoGrid : Panel
    {
        public static readonly DependencyProperty MinItemWidthProperty =
            DependencyProperty.Register(nameof(MinItemWidth), typeof(double), typeof(AutoGrid), new FrameworkPropertyMetadata(150.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty MaxColumnsProperty =
            DependencyProperty.Register(nameof(MaxColumns), typeof(int), typeof(AutoGrid), new FrameworkPropertyMetadata(12, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public double MinItemWidth
        {
            get => (double)GetValue(MinItemWidthProperty);
            set => SetValue(MinItemWidthProperty, value);
        }

        public int MaxColumns
        {
            get => (int)GetValue(MaxColumnsProperty);
            set => SetValue(MaxColumnsProperty, value);
        }

        private double[] _rowHeights = Array.Empty<double>();
        private int _columns = 1;

        protected override Size MeasureOverride(Size available)
        {
            List<UIElement> items = InternalChildren.Cast<UIElement>().Where(c => c.Visibility != Visibility.Collapsed).ToList();
            double width = double.IsInfinity(available.Width) ? MinItemWidth * MaxColumns : available.Width;

            _columns = Math.Clamp((int)(width / MinItemWidth), 1, Math.Max(1, MaxColumns));
            _rowHeights = new double[(items.Count + _columns - 1) / _columns];
            var slot = new Size(width / _columns, double.PositiveInfinity);

            for (int i = 0; i < items.Count; i++)
            {
                items[i].Measure(slot);
                _rowHeights[i / _columns] = Math.Max(_rowHeights[i / _columns], items[i].DesiredSize.Height);
            }

            return new Size(width, _rowHeights.Sum());
        }

        protected override Size ArrangeOverride(Size final)
        {
            double cell = final.Width / _columns, y = 0;
            int i = 0;

            foreach (UIElement item in InternalChildren)
            {
                if (item.Visibility == Visibility.Collapsed)
                    continue;

                int row = i / _columns, column = i % _columns;
                if (row >= _rowHeights.Length)
                    break;

                if (column == 0 && row > 0)
                    y += _rowHeights[row - 1];

                item.Arrange(new Rect(column * cell, y, cell, _rowHeights[row]));
                i++;
            }

            return final;
        }
    }

    public sealed class RowPanel : Panel
    {
        private const double MinTextWidth = 190;

        private bool _stacked;

        protected override Size MeasureOverride(Size available)
        {
            if (InternalChildren.Count < 2)
                return new Size();

            UIElement text = InternalChildren[0], control = InternalChildren[1];
            var endless = new Size(double.PositiveInfinity, double.PositiveInfinity);

            if (double.IsInfinity(available.Width))
            {
                text.Measure(endless);
                control.Measure(endless);
                _stacked = false;
                return new Size(text.DesiredSize.Width + control.DesiredSize.Width, Math.Max(text.DesiredSize.Height, control.DesiredSize.Height));
            }

            control.Measure(new Size(available.Width, double.PositiveInfinity));
            double left = available.Width - control.DesiredSize.Width;
            _stacked = false;

            if (control.DesiredSize.Width > 0 && left < MinTextWidth)
            {
                text.Measure(endless);
                _stacked = left < text.DesiredSize.Width;
            }

            text.Measure(new Size(_stacked ? available.Width : Math.Max(0, available.Width - control.DesiredSize.Width), double.PositiveInfinity));

            return new Size(available.Width, _stacked
                ? text.DesiredSize.Height + 8 + control.DesiredSize.Height
                : Math.Max(text.DesiredSize.Height, control.DesiredSize.Height));
        }

        protected override Size ArrangeOverride(Size final)
        {
            if (InternalChildren.Count < 2)
                return final;

            UIElement text = InternalChildren[0], control = InternalChildren[1];
            double controlWidth = Math.Min(final.Width, control.DesiredSize.Width);

            if (_stacked)
            {
                text.Arrange(new Rect(0, 0, final.Width, text.DesiredSize.Height));
                double top = text.DesiredSize.Height + 8;
                control.Arrange(new Rect(-20, top, final.Width + 20, Math.Max(0, final.Height - top)));
                return final;
            }

            text.Arrange(new Rect(0, 0, final.Width - controlWidth, final.Height));
            control.Arrange(new Rect(final.Width - controlWidth, 0, controlWidth, final.Height));
            return final;
        }
    }
}
