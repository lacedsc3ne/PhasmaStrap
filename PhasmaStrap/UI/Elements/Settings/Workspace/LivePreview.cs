using System.Windows;
using System.Windows.Media;

using PhasmaStrap.UI.ViewModels.Settings;

namespace PhasmaStrap.UI.Elements.Settings.Workspace
{
    public sealed class LivePreview : FrameworkElement
    {
        private const double SceneWidth = 640;
        private const double SceneHeight = 360;
        private const double GameScale = SceneWidth / 1280.0;

        private static readonly Brush Sky = Gradient("#59636B", "#A3ABB0");
        private static readonly Brush Far = Solid("#6E777D");
        private static readonly Brush Near = Solid("#4B5358");
        private static readonly Brush Ground = Solid("#363D41");
        private static readonly Brush Path = Solid("#444C51");
        private static readonly Brush Figure = Solid("#1D2225");
        private static readonly Brush Lit = Solid("#D7DDE1");

        private ImageSource? _hud;
        private ImageSource? _crosshair;

        private static Brush Solid(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }

        private static Brush Gradient(string from, string to)
        {
            var brush = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(from), (Color)ColorConverter.ConvertFromString(to), 90);
            brush.Freeze();
            return brush;
        }

        public void Refresh()
        {
            var settings = App.Settings.Prop;
            var overlays = RenderingViewModel.Shared.Overlays;

            try
            {
                _hud = settings.OverlayHudEnabled ? overlays.HudPreviewActual : null;
                _crosshair = settings.Crosshair ? overlays.CrosshairPreview : null;
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine("LivePreview", $"Could not draw the overlays: {ex.Message}");
            }

            InvalidateVisual();
        }

        protected override Size MeasureOverride(Size available)
        {
            double width = double.IsInfinity(available.Width) ? 288 : available.Width;
            return new Size(width, Math.Round(width * SceneHeight / SceneWidth));
        }

        protected override void OnRender(DrawingContext dc)
        {
            double width = ActualWidth, height = ActualHeight;
            if (width <= 0 || height <= 0)
                return;

            double radius = TryFindResource("PhasmaCornerRadius") is CornerRadius corner ? corner.TopLeft : 9;
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, height), radius, radius));
            dc.PushTransform(new ScaleTransform(width / SceneWidth, height / SceneHeight));

            DrawScene(dc);

            if (_crosshair is not null)
                dc.DrawImage(_crosshair, new Rect(SceneWidth / 2 - 48, SceneHeight / 2 - 48, 96, 96));

            if (_hud is not null)
            {
                double hudWidth = _hud.Width, hudHeight = _hud.Height;
                (int x, int y) = Integrations.Overlays.HudStyle.Current.Place(1280, 720, (int)hudWidth, (int)hudHeight);
                dc.DrawImage(_hud, new Rect(x * GameScale, y * GameScale, hudWidth * GameScale, hudHeight * GameScale));
            }

            dc.Pop();
            dc.Pop();
        }

        private static void DrawScene(DrawingContext dc)
        {
            dc.DrawRectangle(Sky, null, new Rect(0, 0, SceneWidth, 232));

            foreach ((double x, double y, double w) in new[] { (0.0, 150.0, 74.0), (82, 118, 58), (150, 164, 66), (232, 134, 46), (366, 146, 60), (438, 104, 70), (520, 158, 48), (578, 126, 62) })
                dc.DrawRectangle(Far, null, new Rect(x, y, w, 240 - y));

            foreach ((double x, double y, double w) in new[] { (-10.0, 186.0, 96.0), (104, 204, 78), (446, 196, 92), (556, 178, 100) })
                dc.DrawRectangle(Near, null, new Rect(x, y, w, 250 - y));

            dc.DrawRectangle(Ground, null, new Rect(0, 230, SceneWidth, 130));

            var road = new StreamGeometry();
            using (StreamGeometryContext ctx = road.Open())
            {
                ctx.BeginFigure(new Point(296, 230), true, true);
                ctx.LineTo(new Point(344, 230), false, false);
                ctx.LineTo(new Point(470, 360), false, false);
                ctx.LineTo(new Point(170, 360), false, false);
            }
            road.Freeze();
            dc.DrawGeometry(Path, null, road);

            dc.DrawRoundedRectangle(Lit, null, new Rect(308, 236, 24, 22), 4, 4);
            dc.DrawRectangle(Figure, null, new Rect(300, 259, 40, 38));
            dc.DrawRectangle(Lit, null, new Rect(286, 259, 13, 38));
            dc.DrawRectangle(Lit, null, new Rect(341, 259, 13, 38));
            dc.DrawRectangle(Near, null, new Rect(301, 298, 18, 38));
            dc.DrawRectangle(Near, null, new Rect(321, 298, 18, 38));
        }
    }
}
