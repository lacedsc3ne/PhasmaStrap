using System.Drawing;

namespace PhasmaStrap.Extensions
{
    static class BootstrapperIconEx
    {
        public static IReadOnlyCollection<BootstrapperIcon> Selections => new BootstrapperIcon[]
        {
            BootstrapperIcon.IconPhasmaStrap,
            BootstrapperIcon.IconPhasmaStrapClassic,
            BootstrapperIcon.IconCustom
        };

        public static Icon GetIcon(this BootstrapperIcon icon)
        {
            const string LOG_IDENT = "BootstrapperIconEx::GetIcon";

            if (icon == BootstrapperIcon.IconCustom)
            {
                Icon? customIcon = null;
                string location = App.Settings.Prop.BootstrapperIconCustomLocation;

                if (String.IsNullOrEmpty(location))
                {
                    App.Logger.WriteLine(LOG_IDENT, "Warning: custom icon is not set.");
                }
                else
                {
                    try
                    {
                        customIcon = new Icon(location);
                    }
                    catch (Exception ex)
                    {
                        App.Logger.WriteLine(LOG_IDENT, $"Failed to load custom icon!");
                        App.Logger.WriteException(LOG_IDENT, ex);
                    }
                }

                return customIcon ?? Properties.Resources.IconPhasmaStrap;
            }

            return icon switch
            {
                BootstrapperIcon.IconPhasmaStrap => Properties.Resources.IconPhasmaStrap,
                BootstrapperIcon.IconPhasmaStrapClassic => Properties.Resources.IconPhasmaStrapClassic,
                _ => Properties.Resources.IconPhasmaStrap
            };
        }
    }
}
