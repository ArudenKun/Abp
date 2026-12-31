# Getting started with the Virtual File System

Files under `VirtualFiles` are included as embedded resources in the
`Abp.AspNet.SampleApp.Domain.Shared` assembly.

The sample registers them with:

```csharp
Configure<AbpVirtualFileSystemOptions>(options =>
{
    options.FileSets.AddEmbedded<SampleAppDomainSharedModule>(
        baseFolder: "/VirtualFiles"
    );
});
```

At runtime, inject `IVirtualFileProvider` to call `GetFileInfo` and
`GetDirectoryContents`.
