using System.Runtime.InteropServices;
using Ion.Core.Configuration;

namespace Ion.Modules.Main.ViewModels
{
    public sealed class AboutViewModel
    {
        public AboutViewModel(AppOptions options)
        {
            ProductName = options.ProductName;
            CompanyName = options.CompanyName;
            VersionText = $"v{options.Version}";
        }

        public string ProductName { get; }
        public string CompanyName { get; }
        public string VersionText { get; }
        public string RuntimeDescription => RuntimeInformation.FrameworkDescription;
    }
}
