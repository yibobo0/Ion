using Ion.Modules.Debug.Views;
using Ion.Shared.UI.Constants;
using Prism.Ioc;
using Prism.Modularity;

namespace Ion.Modules.Debug
{
    /// <summary>设备调试模块：设备状态与温控实时遥测。</summary>
    public class DebugModule : IModule
    {
        public void RegisterTypes(IContainerRegistry containerRegistry)
        {
            containerRegistry.RegisterForNavigation<DebugView>(ViewNames.Debug);
        }

        public void OnInitialized(IContainerProvider containerProvider)
        {
        }
    }
}
