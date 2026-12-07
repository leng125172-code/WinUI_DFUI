using WinUI.DFUI.Gallery.Samples.Legacy.DataLists;
using WinUI.DFUI.Hosting;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;
public sealed class TableGalleryViewModel(IDeviceListSource source) : IDfuiViewModel
{
    public DeviceListViewModel Data { get; } = new(source);
    public void Activate(DfuiNavigationContext context) => Data.Activate(context);
    public void Deactivate(DfuiNavigationContext context) => Data.Deactivate(context);
}
