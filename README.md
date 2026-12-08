# Saraff.TwainX (.NET Standard 2.0)
Saraff.TwainX is the skillful scanning component which allows you to control work of flatbed scanner, web and digital camera and any other TWAIN device from .NET environment. You can use this library in your programs written in any programming languages compatible with .NET technology.

![license: LGPL 3.0 or later](https://img.shields.io/badge/license-LGPL%203.0%20or%20later-blue?style=flat&logo=git) ![NuGet version](https://img.shields.io/nuget/v/Saraff.TwainX.svg?style=flat&logo=nuget) ![NuGet downloads](https://img.shields.io/nuget/dt/Saraff.TwainX.svg?style=flat&logo=nuget)

## Products

This repository contains two separate products. They are not interchangeable: the package id, assembly name, namespace and public API are different.

| Product | Branch | Package | Target | Main class | Image transfer |
|---|---|---|---|---|---|
| **Saraff.Twain** | `master` | `Saraff.Twain` | `net462`, `net8.0-windows` | `Saraff.Twain.Twain32` | `System.Drawing.Image` / WPF `ImageSource` |
| **Saraff.TwainX** | `twainx` | `Saraff.TwainX` | `netstandard2.0` | `Saraff.TwainX.TwainX` | `Stream` via `IImageFactory<T>` |

### Saraff.TwainX (this branch)

Cross-platform implementation for TWAIN 2.x (DS2) data sources. It does not depend on WinForms or WPF, uses `IntPtr` for the parent window and transfers images as streams.

- `ShowUI` defaults to `false`.
- `Parent` is `IntPtr` and is applied to `DG_CONTROL / DAT_USERINTERFACE / MSG_ENABLEDS`.
- `Acquire()` requires a TWAIN 2.x/DS2 data source and a TWAIN 2.x DSM.
- `DsmPath` can be used to point to a non-default `libtwaindsm` / `TWAINDSM` library.

### Asynchronous acquisition

`AcquireAsync` uses a dedicated session thread. On Windows the thread is STA and pumps Win32 messages; on other platforms it is a serialized background thread without a Win32 message pump.

```csharp
using var session = new TwainXAcquisitionSession(new TwainXAcquireOptions {
    ShowUI = true,
    DisableAfterAcquire = true,
    MaxImages = 1
});
using var result = await session.AcquireAsync();
foreach (var stream in result.Streams) {
    // stream is a result-owned MemoryStream copied from the transfer
}
```

The overload with a callback runs it on the session thread after the data source is opened and before it is enabled. This is the point where capabilities, image layout and other data source settings can be applied:

```csharp
using var result = await session.AcquireAsync(twain => {
    twain.Capabilities.XResolution.Set(300);
    twain.Capabilities.YResolution.Set(300);
    twain.Capabilities.PixelType.Set(TwPixelType.Gray);
});
```

The synchronous `Acquire()` API remains available and unchanged.

### File system (DAT_FILESYSTEM)

`Saraff.TwainX` exposes the TWAIN `DG_CONTROL / DAT_FILESYSTEM` operations through `twain.FileSystem`. Use it while the data source is open to check support, browse directories, read entries and select a camera before enabling the source:

```csharp
using var twain = new TwainX();
twain.OpenDSM();
twain.SelectSource();
twain.OpenDataSource();
try {
    if (twain.FileSystem.IsSupported) {
        twain.FileSystem.ChangeDirectory("/");
        var cameras = twain.FileSystem.GetCameras();
        foreach (var entry in cameras) {
            // entry.Path, entry.FileType, entry.DeviceGroupMask, ...
        }
        if (cameras.Count > 0) {
            twain.FileSystem.ChangeDirectory(cameras[0].Path);
        }
    }
} finally {
    twain.CloseDataSource();
    twain.CloseDSM();
}
```

`GetFirstFile` / `GetNextFile` provide low-level enumeration and `GetInfo` reads details; `GetEntries` and `GetCameras` close the browse context for you. The browse context is reset when the source or DSM is closed.

For asynchronous acquisition, `TwainXAcquisitionSession.AcquireAsync(Action<TwainX> configure)` runs the callback after the data source is opened and before it is enabled. That callback is the place to select the camera through `twain.FileSystem`:

```csharp
using var result = await session.AcquireAsync(twain => {
    if (twain.FileSystem.IsSupported) {
        twain.FileSystem.ChangeDirectory("/camera/path");
    }
});
```

```
Install-Package Saraff.TwainX
```

### Saraff.Twain

Windows implementation. Supports TWAIN 1.x and TWAIN 2.x data sources, WinForms/WPF parents, `System.Drawing.Image` results and the `Twain32` component.

```
Install-Package Saraff.Twain
```

## Documented differences

Do not assume that `Twain32` and `TwainX` have identical defaults or signatures:

- `ShowUI` defaults to `true` in `Twain32` and to `false` in `TwainX`.
- `Parent` is `IWin32Window` in `Twain32` and `IntPtr` in `TwainX`.
- `Twain32` exposes `GetImage`, `ImageCount`, `Image`, `ImageSource`, `IsTwain2Enable` and `IsTwain2Supported`; `TwainX` does not.
- `TwainX` requires a TWAIN 2.x/DS2 source and a TWAIN 2.x DSM.
- `TwainX.EndXferEventArgs.Stream` exposes the underlying stream; it is rewound to the beginning and remains owned by the event args.

## Build

```
dotnet build Saraff.TwainX.csproj -c Release
dotnet test tests/Saraff.TwainX.Tests/Saraff.TwainX.Tests.csproj -c Release
```

Also, you can see: 
* [NuGet package of the Saraff.TwainX](https://www.nuget.org/packages/Saraff.TwainX/)
* [Saraff.TwainX Extensions (LINQ to TWAIN)](https://github.com/saraff-9EB1047A4BEB4cef8506B29BA325BD5A/Saraff.Twain.Extensions/tree/twainx)
* [Wiki of the Saraff.TwainX](https://saraff-9eb1047a4beb4cef8506b29ba325bd5a.github.io/sarafftwainx/)
* [Samples](https://saraff-9eb1047a4beb4cef8506b29ba325bd5a.github.io/sarafftwainx/#samples)
