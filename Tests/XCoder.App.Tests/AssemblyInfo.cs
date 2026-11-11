using Xunit;

// 多个测试类会操作同一批静态状态（ThemeService.FilePath、QuickToolsStore.FilePath、
// ShellPreferenceStore.FilePath、CredentialStore.Instance 等），并行执行会互相覆盖导致偶发失败。
// 测试总量不大（数百项、秒级），统一串行执行换取稳定。
[assembly: CollectionBehavior(DisableTestParallelization = true)]
