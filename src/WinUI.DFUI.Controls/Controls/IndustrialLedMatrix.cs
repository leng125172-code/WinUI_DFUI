using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;

namespace WinUI.DFUI.Controls;

/// <summary>Native virtualizing IO grid reusing the data-list selection, state and lifecycle contract. Host it in a finite viewport.</summary>
public class IndustrialLedMatrix : IndustrialDataList
{
    public IndustrialLedMatrix() => DefaultStyleKey = typeof(IndustrialLedMatrix);
    protected override AutomationPeer OnCreateAutomationPeer() => new MatrixPeer(this);
    private sealed class MatrixPeer(IndustrialLedMatrix owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(IndustrialLedMatrix);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? ControlsText.Get("LedMatrixName") : base.GetNameCore();
    }
}
