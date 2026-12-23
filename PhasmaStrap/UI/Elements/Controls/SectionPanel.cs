using System.Windows;
using System.Windows.Controls;

namespace PhasmaStrap.UI.Elements.Controls
{
    public sealed class SectionPanel : Panel
    {
        private const double LabelWidth = 168;
        private const double Gap = 28;
        private const double SideBySideFrom = 680;
        private const double StackedGap = 10;

        private bool _side;
        private double _headerHeight;

        private static bool Shown(UIElement element) => element.Visibility != Visibility.Collapsed;

        protected override Size MeasureOverride(Size available)
        {
            if (InternalChildren.Count < 3)
                return new Size();

            UIElement label = InternalChildren[0], actions = InternalChildren[1], rows = InternalChildren[2];
            double width = double.IsInfinity(available.Width) ? 800 : available.Width;
            var free = new Size(width, double.PositiveInfinity);

            if (!Shown(label))
            {
                rows.Measure(free);
                return new Size(width, rows.DesiredSize.Height);
            }

            actions.Measure(free);
            Size wanted = actions.DesiredSize;
            _side = width >= SideBySideFrom && wanted.Width <= LabelWidth;

            if (_side)
            {
                label.Measure(new Size(LabelWidth, double.PositiveInfinity));
                _headerHeight = label.DesiredSize.Height;
                rows.Measure(new Size(width - LabelWidth - Gap, double.PositiveInfinity));
                double left = _headerHeight + (wanted.Height > 0 ? StackedGap + wanted.Height : 0);
                return new Size(width, Math.Max(left, rows.DesiredSize.Height));
            }

            double textWidth = Math.Max(120, width - wanted.Width - (wanted.Width > 0 ? Gap : 0));
            label.Measure(new Size(textWidth, double.PositiveInfinity));
            rows.Measure(free);
            _headerHeight = Math.Max(label.DesiredSize.Height, wanted.Height);
            return new Size(width, _headerHeight + StackedGap + rows.DesiredSize.Height);
        }

        protected override Size ArrangeOverride(Size final)
        {
            if (InternalChildren.Count < 3)
                return final;

            UIElement label = InternalChildren[0], actions = InternalChildren[1], rows = InternalChildren[2];
            Size wanted = actions.DesiredSize;

            if (!Shown(label))
            {
                rows.Arrange(new Rect(final));
                return final;
            }

            if (_side)
            {
                label.Arrange(new Rect(0, 0, LabelWidth, _headerHeight));
                actions.Arrange(new Rect(0, _headerHeight + StackedGap, LabelWidth, wanted.Height));
                rows.Arrange(new Rect(LabelWidth + Gap, 0, Math.Max(0, final.Width - LabelWidth - Gap), final.Height));
                return final;
            }

            label.Arrange(new Rect(0, 0, Math.Max(0, final.Width - wanted.Width), _headerHeight));
            actions.Arrange(new Rect(Math.Max(0, final.Width - wanted.Width), (_headerHeight - wanted.Height) / 2, wanted.Width, wanted.Height));
            double top = _headerHeight + StackedGap;
            rows.Arrange(new Rect(0, top, final.Width, Math.Max(0, final.Height - top)));
            return final;
        }
    }
}
