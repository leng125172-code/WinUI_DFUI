using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Samples.Legacy.Forms;
namespace WinUI.DFUI.HostingTests;
[TestClass]
public sealed class FormTests
{
    private sealed class Store : IDeviceSettingsStore
    {
        public sealed record Validation(string Code, CancellationToken Token, TaskCompletionSource<bool> Result);
        public sealed record Save(DeviceSettings Settings, bool SimulateFailure, CancellationToken Token, TaskCompletionSource<bool> Result);
        public List<Validation> Validations { get; } = [];
        public List<Save> Saves { get; } = [];
        public bool? ImmediateValidation { get; set; }
        public bool ImmediateSave { get; set; }
        public Task<bool> IsCodeAvailableAsync(string code, CancellationToken token)
        {
            if (ImmediateValidation is { } value) return Task.FromResult(value);
            var result = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously); Validations.Add(new(code, token, result)); return result.Task;
        }
        public Task SaveAsync(DeviceSettings settings, bool simulateFailure, CancellationToken token)
        {
            var result = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously); Saves.Add(new(settings, simulateFailure, token, result));
            if (ImmediateSave) result.SetResult(true); return result.Task;
        }
    }
    private static async Task Until(Func<bool> condition)
    { using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3)); while (!condition()) await Task.Delay(10, timeout.Token); }
    [TestMethod]
    public async Task LocalFormRulesReportEveryFieldWithoutCallingStore()
    {
        var store = new Store(); var vm = new DeviceFormViewModel(store) { Name = " ", Code = "invalid", IntervalText = "NaN" };
        await vm.SaveAsync(); Assert.AreEqual(3, vm.Errors.Count); Assert.AreEqual(FormSaveState.Error, vm.State);
        Assert.IsFalse(string.IsNullOrEmpty(vm.NameError)); Assert.IsFalse(string.IsNullOrEmpty(vm.CodeError)); Assert.IsFalse(string.IsNullOrEmpty(vm.IntervalError));
        Assert.AreEqual(0, store.Validations.Count); Assert.AreEqual(0, store.Saves.Count); Assert.IsTrue(vm.CanEdit && vm.CanSave);
    }
    [TestMethod]
    public async Task UnavailableFormCodeStopsSaveAndSuccessfulRetryBecomesBaseline()
    {
        var store = new Store { ImmediateValidation = false, ImmediateSave = true }; var vm = new DeviceFormViewModel(store) { Code = "USED" };
        await vm.SaveAsync(); Assert.IsTrue(vm.HasErrors); Assert.AreEqual(0, store.Saves.Count);
        store.ImmediateValidation = true; vm.Code = "LINE-B"; vm.Name = "  New device  "; await vm.SaveAsync();
        Assert.AreEqual(FormSaveState.Saved, vm.State); Assert.IsFalse(vm.IsDirty || vm.HasErrors); Assert.AreEqual("New device", vm.Name);
        vm.Name = "Discard"; vm.Cancel(); Assert.AreEqual("New device", vm.Name); Assert.AreEqual("LINE-B", vm.Code);
    }
    [TestMethod]
    public async Task FormCancelRestoresBaselineAndRejectsLateValidation()
    {
        var store = new Store(); var vm = new DeviceFormViewModel(store) { Code = "SLOW" }; var pending = vm.SaveAsync();
        Assert.IsTrue(vm.IsBusy && !vm.CanEdit && !vm.CanSave && vm.CanCancel); vm.Cancel(); Assert.IsTrue(store.Validations[0].Token.IsCancellationRequested);
        store.Validations[0].Result.SetResult(true); await pending;
        Assert.AreEqual(FormSaveState.Canceled, vm.State); Assert.AreEqual("LINE-A", vm.Code); Assert.AreEqual(0, store.Saves.Count); Assert.IsFalse(vm.IsDirty);
    }
    [TestMethod]
    public async Task OldFormValidationFailureCannotReplaceNewerSavedState()
    {
        var store = new Store { ImmediateSave = true }; var vm = new DeviceFormViewModel(store) { Code = "OLD" }; var old = vm.SaveAsync(); vm.Cancel();
        store.ImmediateValidation = true; vm.Code = "NEW"; await vm.SaveAsync(); store.Validations[0].Result.SetException(new IOException("late")); await old;
        Assert.AreEqual(FormSaveState.Saved, vm.State); Assert.IsFalse(vm.HasErrors); StringAssert.Contains(vm.SavedSummary, "NEW");
    }
    [TestMethod]
    public async Task LeavingFormRejectsLateSaveAndPreservesDraftOnReturn()
    {
        var store = new Store { ImmediateValidation = true }; var vm = new DeviceFormViewModel(store) { Name = "Draft" }; var pending = vm.SaveAsync();
        Assert.AreEqual(1, store.Saves.Count); vm.Deactivate(null!); Assert.IsTrue(store.Saves[0].Token.IsCancellationRequested);
        store.Saves[0].Result.SetResult(true); await pending; Assert.AreEqual(FormSaveState.Canceled, vm.State); StringAssert.Contains(vm.SavedSummary, "装配线 A");
        Assert.IsFalse(vm.CanEdit || vm.CanSave); vm.Activate(null!); Assert.IsTrue(vm.CanEdit && vm.IsDirty); Assert.AreEqual("Draft", vm.Name);
    }
    [TestMethod]
    public async Task RepeatedFormSubmitDuringValidationDoesNotDuplicateSave()
    {
        var store = new Store { ImmediateSave = true }; var vm = new DeviceFormViewModel(store); var pending = vm.SaveAsync(); await vm.SaveAsync();
        Assert.AreEqual(1, store.Validations.Count); store.Validations[0].Result.SetResult(true); await pending; Assert.AreEqual(1, store.Saves.Count);
    }
    [TestMethod]
    public async Task FormSaveFailureRetainsDraftAndBaselineForRetry()
    {
        var store = new Store { ImmediateValidation = true }; var vm = new DeviceFormViewModel(store) { Name = "Changed", SimulateSaveFailure = true }; var pending = vm.SaveAsync();
        Assert.IsTrue(store.Saves[0].SimulateFailure); store.Saves[0].Result.SetException(new IOException("offline")); await pending;
        Assert.AreEqual(FormSaveState.Error, vm.State); Assert.IsTrue(vm.HasErrors && vm.CanSave && vm.IsDirty); StringAssert.Contains(vm.SavedSummary, "装配线 A"); Assert.AreEqual("Changed", vm.Name);
        store.ImmediateSave = true; vm.SimulateSaveFailure = false; await vm.SaveAsync(); Assert.AreEqual(FormSaveState.Saved, vm.State); Assert.IsFalse(vm.IsDirty || vm.HasErrors);
    }
    [TestMethod]
    public async Task EditingFormDuringSaveInvalidatesOldAcknowledgement()
    {
        var store = new Store { ImmediateValidation = true }; var vm = new DeviceFormViewModel(store) { Name = "Old draft" }; var old = vm.SaveAsync();
        vm.Name = "New draft"; Assert.IsTrue(store.Saves[0].Token.IsCancellationRequested); store.Saves[0].Result.SetResult(true); await old;
        Assert.AreEqual(FormSaveState.Idle, vm.State); Assert.AreEqual("New draft", vm.Name); StringAssert.Contains(vm.SavedSummary, "装配线 A");
        store.ImmediateSave = true; await vm.SaveAsync(); Assert.AreEqual(FormSaveState.Saved, vm.State); StringAssert.Contains(vm.SavedSummary, "New draft");
    }
}
