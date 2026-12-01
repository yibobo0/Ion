using Ion.Core.Constants;
using Ion.Modules.Settings.Views;
using Prism.Ioc;
using Prism.Modularity;

namespace Ion.Modules.Settings
{
    public class SettingsModule : IModule
    {
        public void RegisterTypes(IContainerRegistry containerRegistry)
        {
            containerRegistry.RegisterForNavigation<SettingsView>(ViewNames.Settings);
        }

        public void OnInitialized(IContainerProvider containerProvider)
        {
        }
    }
}
