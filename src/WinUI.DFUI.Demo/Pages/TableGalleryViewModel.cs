using WinUI.DFUI.Demo.DataLists;
using WinUI.DFUI.Hosting;
namespace WinUI.DFUI.Demo.Pages;
public sealed class TableGalleryViewModel(IDeviceListSource source) : IDfuiViewModel
{
    public DeviceListViewModel Data { get; } = new(source);
    public void Activate(DfuiNavigationContext context) => Data.Activate(context);
    public void Deactivate(DfuiNavigationContext context) => Data.Deactivate(context);
}
