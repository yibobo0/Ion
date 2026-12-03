using Ion.Modules.Analysis.Views;
using Ion.Shared.UI.Constants;
using Prism.Ioc;
using Prism.Modularity;

namespace Ion.Modules.Analysis;

public sealed class AnalysisModule : IModule
{
    public void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterForNavigation<AnalysisView>(ViewNames.Analysis);
    }

    public void OnInitialized(IContainerProvider containerProvider)
    {
    }
}
