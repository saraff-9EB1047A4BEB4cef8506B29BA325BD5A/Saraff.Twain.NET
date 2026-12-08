using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Saraff.Twain;
using Xunit;

namespace Saraff.Twain.Tests;

public sealed class TwainFileSystemTests
{
    [Fact]
    public void TwFileSystemData_HasExpectedLayout() {
        var contextEnd = IntPtr.Size == 8 ? 520 : 516;
        var expectedSize = IntPtr.Size == 8 ? 1128 : 1124;

        Assert.Equal(expectedSize, Marshal.SizeOf(typeof(TwFileSystemData)));
        Assert.Equal(0, OffsetOf(nameof(TwFileSystemData.InputName)));
        Assert.Equal(256, OffsetOf(nameof(TwFileSystemData.OutputName)));
        Assert.Equal(512, OffsetOf(nameof(TwFileSystemData.Context)));
        Assert.Equal(contextEnd, OffsetOf(nameof(TwFileSystemData.Recursive)));
        Assert.Equal(contextEnd + 4, OffsetOf(nameof(TwFileSystemData.FileType)));
        Assert.Equal(contextEnd + 8, OffsetOf(nameof(TwFileSystemData.Size)));
        Assert.Equal(contextEnd + 12, OffsetOf(nameof(TwFileSystemData.CreateTimeDate)));
        Assert.Equal(contextEnd + 46, OffsetOf(nameof(TwFileSystemData.ModifiedTimeDate)));
        Assert.Equal(contextEnd + 80, OffsetOf(nameof(TwFileSystemData.FreeSpace)));
        Assert.Equal(contextEnd + 84, OffsetOf(nameof(TwFileSystemData.NewImageSize)));
        Assert.Equal(contextEnd + 88, OffsetOf(nameof(TwFileSystemData.NumberOfFiles)));
        Assert.Equal(contextEnd + 92, OffsetOf(nameof(TwFileSystemData.NumberOfSnippets)));
        Assert.Equal(contextEnd + 96, OffsetOf(nameof(TwFileSystemData.DeviceGroupMask)));
        Assert.Equal(contextEnd + 100, OffsetOf(nameof(TwFileSystemData.Reserved)));
    }

    [Fact]
    public void TwainFileType_HasExpectedValues() {
        Assert.Equal(0, (int)TwainFileType.Camera);
        Assert.Equal(1, (int)TwainFileType.CameraTop);
        Assert.Equal(2, (int)TwainFileType.CameraBottom);
        Assert.Equal(3, (int)TwainFileType.CameraPreview);
        Assert.Equal(4, (int)TwainFileType.Domain);
        Assert.Equal(5, (int)TwainFileType.Host);
        Assert.Equal(6, (int)TwainFileType.Directory);
        Assert.Equal(7, (int)TwainFileType.Image);
        Assert.Equal(8, (int)TwainFileType.Unknown);
    }

    [Fact]
    public void IsSupported_WhenSourceClosed_ReturnsFalse() {
        var host = new FakeFileSystemHost { IsSourceOpen = false };
        host.CapHandler = _ => throw new InvalidOperationException("must not be called");
        var fileSystem = new TwainFileSystem(host);

        Assert.False(fileSystem.IsSupported);
    }

    [Fact]
    public void IsSupported_WhenEnumerableContainsFileSystem_ReturnsTrue() {
        var host = new FakeFileSystemHost();
        host.CapHandler = _ => new object[] { (ushort)TwDAT.Identity, (ushort)TwDAT.FileSystem };
        var fileSystem = new TwainFileSystem(host);

        Assert.True(fileSystem.IsSupported);
    }

    [Fact]
    public void IsSupported_WhenEnumerableDoesNotContainFileSystem_ReturnsFalse() {
        var host = new FakeFileSystemHost();
        host.CapHandler = _ => new object[] { (ushort)TwDAT.Identity, (ushort)TwDAT.Capability };
        var fileSystem = new TwainFileSystem(host);

        Assert.False(fileSystem.IsSupported);
    }

    [Fact]
    public void IsSupported_WhenEnumerationContainsFileSystem_ReturnsTrue() {
        var host = new FakeFileSystemHost();
        host.CapHandler = _ => Twain32.Enumeration.FromArray(new object[] { (ushort)TwDAT.FileSystem });
        var fileSystem = new TwainFileSystem(host);

        Assert.True(fileSystem.IsSupported);
    }

    [Fact]
    public void IsSupported_WhenScalarIsFileSystem_ReturnsTrue() {
        var host = new FakeFileSystemHost();
        host.CapHandler = _ => (ushort)TwDAT.FileSystem;
        var fileSystem = new TwainFileSystem(host);

        Assert.True(fileSystem.IsSupported);
    }

    [Fact]
    public void IsSupported_WhenCapabilityThrows_ReturnsFalse() {
        var host = new FakeFileSystemHost();
        host.CapHandler = _ => throw new TwainException(TwCC.CapUnsupported, TwRC.Failure);
        var fileSystem = new TwainFileSystem(host);

        Assert.False(fileSystem.IsSupported);
    }

    [Fact]
    public void IsSupported_WhenUnexpectedError_Propagates() {
        var host = new FakeFileSystemHost();
        host.CapHandler = _ => throw new InvalidOperationException("thread failure");
        var fileSystem = new TwainFileSystem(host);

        Assert.Throws<InvalidOperationException>(() => fileSystem.IsSupported);
    }

    [Fact]
    public void ChangeDirectory_ReturnsOutputName() {
        var host = new FakeFileSystemHost();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            Assert.Equal(TwDAT.FileSystem, dat);
            Assert.Equal(TwMSG.ChangeDirectory, msg);
            Assert.Equal("/camera", data.InputName);
            data.OutputName = "/camera/";
            return TwRC.Success;
        };
        var fileSystem = new TwainFileSystem(host);

        var result = fileSystem.ChangeDirectory("/camera");

        Assert.Equal("/camera/", result);
    }

    [Fact]
    public void ChangeDirectory_NullPath_Throws() {
        var fileSystem = new TwainFileSystem(new FakeFileSystemHost());

        Assert.Throws<ArgumentNullException>(() => fileSystem.ChangeDirectory(null));
    }

    [Fact]
    public void ChangeDirectory_Error_ThrowsTwainExceptionWithConditionCode() {
        var host = new FakeFileSystemHost();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            host.Status = TwCC.BadValue;
            return TwRC.Failure;
        };
        var fileSystem = new TwainFileSystem(host);

        var exception = Assert.Throws<TwainException>(() => fileSystem.ChangeDirectory("/bad"));

        Assert.Equal(TwCC.BadValue, exception.ConditionCode);
        Assert.Equal(TwRC.Failure, exception.ReturnCode);
    }

    [Fact]
    public void GetFirstFile_SavesContextAndGetNextFile_UsesIt() {
        var host = new FakeFileSystemHost();
        long nextContext = -1;
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            if(msg == TwMSG.GetFirstFile) {
                data.Context = (IntPtr)42;
                data.OutputName = "first";
                data.FileType = (int)TwainFileType.Camera;
                return TwRC.Success;
            }
            if(msg == TwMSG.GetNextFile) {
                nextContext = data.Context.ToInt64();
                data.OutputName = "next";
                data.FileType = (int)TwainFileType.Image;
                return TwRC.Success;
            }
            return TwRC.Failure;
        };
        var fileSystem = new TwainFileSystem(host);

        var first = fileSystem.GetFirstFile();
        var next = fileSystem.GetNextFile();

        Assert.Equal("first", first.Path);
        Assert.Equal(TwainFileType.Camera, first.FileType);
        Assert.Equal("next", next.Path);
        Assert.Equal(42, nextContext);
    }

    [Fact]
    public void GetFirstFile_WhenFileNotFound_ReturnsNull() {
        var host = new FakeFileSystemHost();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            host.Status = TwCC.FileNotFound;
            return TwRC.Failure;
        };
        var fileSystem = new TwainFileSystem(host);

        Assert.Null(fileSystem.GetFirstFile());
        Assert.Equal(0, host.Count(TwMSG.GetClose));
    }

    [Fact]
    public void GetFirstFile_OtherError_ThrowsTwainException() {
        var host = new FakeFileSystemHost();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            host.Status = TwCC.BadProtocol;
            return TwRC.Failure;
        };
        var fileSystem = new TwainFileSystem(host);

        var exception = Assert.Throws<TwainException>(() => fileSystem.GetFirstFile());

        Assert.Equal(TwCC.BadProtocol, exception.ConditionCode);
    }

    [Fact]
    public void GetFirstFile_TwiceWithoutClose_ThrowsSeqError() {
        var host = new FakeFileSystemHost();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            data.Context = (IntPtr)7;
            data.OutputName = "first";
            data.FileType = (int)TwainFileType.Camera;
            return TwRC.Success;
        };
        var fileSystem = new TwainFileSystem(host);

        fileSystem.GetFirstFile();
        var exception = Assert.Throws<TwainException>(() => fileSystem.GetFirstFile());

        Assert.Equal(TwCC.SeqError, exception.ConditionCode);
        Assert.Equal(TwRC.Failure, exception.ReturnCode);
        Assert.Equal(1, host.Count(TwMSG.GetFirstFile));
    }

    [Fact]
    public void GetFirstFile_WhenSourceClosed_ThrowsInvalidOperationException() {
        var host = new FakeFileSystemHost { IsSourceOpen = false };
        var fileSystem = new TwainFileSystem(host);

        Assert.Throws<InvalidOperationException>(() => fileSystem.GetFirstFile());
    }

    [Fact]
    public void GetNextFile_WithoutContext_ThrowsSeqError() {
        var fileSystem = new TwainFileSystem(new FakeFileSystemHost());

        var exception = Assert.Throws<TwainException>(() => fileSystem.GetNextFile());

        Assert.Equal(TwCC.SeqError, exception.ConditionCode);
    }

    [Fact]
    public void GetNextFile_FileNotFound_ReturnsNullAndKeepsContext() {
        var host = new FakeFileSystemHost();
        var contexts = new List<long>();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            if(msg == TwMSG.GetFirstFile) {
                data.Context = (IntPtr)0x77;
                data.OutputName = "first";
                data.FileType = (int)TwainFileType.Camera;
                return TwRC.Success;
            }
            contexts.Add(data.Context.ToInt64());
            host.Status = TwCC.FileNotFound;
            return TwRC.Failure;
        };
        var fileSystem = new TwainFileSystem(host);

        fileSystem.GetFirstFile();

        Assert.Null(fileSystem.GetNextFile());
        Assert.Null(fileSystem.GetNextFile());
        Assert.Equal(new long[] { 0x77, 0x77 }, contexts);
    }

    [Fact]
    public void GetInfo_EmptyWithoutContext_ThrowsSeqError() {
        var host = new FakeFileSystemHost();
        var fileSystem = new TwainFileSystem(host);

        var exception = Assert.Throws<TwainException>(() => fileSystem.GetInfo());

        Assert.Equal(TwCC.SeqError, exception.ConditionCode);
        Assert.Equal(0, host.Count(TwMSG.GetInfo));
    }

    [Fact]
    public void GetInfo_EmptyWithContext_PassesContextAndReturnsData() {
        var host = new FakeFileSystemHost();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            if(msg == TwMSG.GetFirstFile) {
                data.Context = (IntPtr)0x55;
                data.OutputName = "first";
                data.FileType = (int)TwainFileType.Camera;
                return TwRC.Success;
            }
            Assert.Equal(TwMSG.GetInfo, msg);
            Assert.Equal(0x55, data.Context.ToInt64());
            data.OutputName = "info";
            data.FileType = (int)TwainFileType.Image;
            return TwRC.Success;
        };
        var fileSystem = new TwainFileSystem(host);
        fileSystem.GetFirstFile();

        var info = fileSystem.GetInfo();

        Assert.Equal("info", info.Path);
        Assert.Equal(TwainFileType.Image, info.FileType);
    }

    [Fact]
    public void GetInfo_WithPath_PassesInputName() {
        var host = new FakeFileSystemHost();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            Assert.Equal(TwMSG.GetInfo, msg);
            Assert.Equal("/camera", data.InputName);
            data.OutputName = "/camera";
            data.FileType = (int)TwainFileType.Camera;
            data.Size = 11;
            data.FreeSpace = 12;
            data.NewImageSize = 13;
            data.NumberOfFiles = 14;
            data.NumberOfSnippets = 15;
            data.DeviceGroupMask = 16;
            data.CreateTimeDate = "created";
            data.ModifiedTimeDate = "modified";
            return TwRC.Success;
        };
        var fileSystem = new TwainFileSystem(host);

        var info = fileSystem.GetInfo("/camera");

        Assert.Equal("/camera", info.Path);
        Assert.Equal(TwainFileType.Camera, info.FileType);
        Assert.True(info.IsCamera);
        Assert.Equal(11u, info.Size);
        Assert.Equal(12u, info.FreeSpace);
        Assert.Equal(13, info.NewImageSize);
        Assert.Equal(14u, info.NumberOfFiles);
        Assert.Equal(15u, info.NumberOfSnippets);
        Assert.Equal(16u, info.DeviceGroupMask);
        Assert.Equal("created", info.CreateTimeDate);
        Assert.Equal("modified", info.ModifiedTimeDate);
    }

    [Fact]
    public void GetEntries_EmptyDirectory_ReturnsEmptyListAndDoesNotClose() {
        var host = new FakeFileSystemHost();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            host.Status = TwCC.FileNotFound;
            return TwRC.Failure;
        };
        var fileSystem = new TwainFileSystem(host);

        var entries = fileSystem.GetEntries();

        Assert.Empty(entries);
        Assert.Equal(0, host.Count(TwMSG.GetClose));
    }

    [Fact]
    public void GetEntries_Multiple_ClosesContextExactlyOnce() {
        var host = new FakeFileSystemHost();
        var closeContexts = new List<long>();
        var next = 0;
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            switch(msg) {
                case TwMSG.GetFirstFile:
                    data.Context = (IntPtr)9;
                    data.OutputName = "a";
                    data.FileType = (int)TwainFileType.Camera;
                    return TwRC.Success;
                case TwMSG.GetNextFile:
                    next++;
                    if(next == 1) {
                        data.Context = (IntPtr)9;
                        data.OutputName = "b";
                        data.FileType = (int)TwainFileType.Directory;
                        return TwRC.Success;
                    }
                    if(next == 2) {
                        data.Context = (IntPtr)9;
                        data.OutputName = "c";
                        data.FileType = (int)TwainFileType.Image;
                        return TwRC.Success;
                    }
                    host.Status = TwCC.FileNotFound;
                    return TwRC.Failure;
                case TwMSG.GetClose:
                    closeContexts.Add(data.Context.ToInt64());
                    return TwRC.Success;
            }
            return TwRC.Failure;
        };
        var fileSystem = new TwainFileSystem(host);

        var entries = fileSystem.GetEntries();

        Assert.Equal(3, entries.Count);
        Assert.Equal(new long[] { 9 }, closeContexts);
        Assert.Equal(1, host.Count(TwMSG.GetClose));
    }

    [Fact]
    public void GetEntries_DoesNotClosePreexistingContext() {
        var host = new FakeFileSystemHost();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            if(msg == TwMSG.GetFirstFile) {
                data.Context = (IntPtr)1;
                data.OutputName = "first";
                data.FileType = (int)TwainFileType.Camera;
            }
            return TwRC.Success;
        };
        var fileSystem = new TwainFileSystem(host);
        fileSystem.GetFirstFile();

        var exception = Assert.Throws<TwainException>(() => fileSystem.GetEntries());

        Assert.Equal(TwCC.SeqError, exception.ConditionCode);
        Assert.Equal(0, host.Count(TwMSG.GetClose));
        fileSystem.CloseContext();
    }

    [Fact]
    public void GetEntries_CloseErrorAfterSuccessfulEnumeration_Propagates() {
        var host = new FakeFileSystemHost();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            switch(msg) {
                case TwMSG.GetFirstFile:
                    data.Context = (IntPtr)1;
                    data.OutputName = "first";
                    data.FileType = (int)TwainFileType.Camera;
                    return TwRC.Success;
                case TwMSG.GetNextFile:
                    host.Status = TwCC.FileNotFound;
                    return TwRC.Failure;
                case TwMSG.GetClose:
                    host.Status = TwCC.FileWriteError;
                    return TwRC.Failure;
            }
            return TwRC.Failure;
        };
        var fileSystem = new TwainFileSystem(host);

        var exception = Assert.Throws<TwainException>(() => fileSystem.GetEntries());

        Assert.Equal(TwCC.FileWriteError, exception.ConditionCode);
        Assert.Equal(1, host.Count(TwMSG.GetClose));
    }

    [Fact]
    public void GetEntries_DoesNotMaskOriginalExceptionWithCloseError() {
        var host = new FakeFileSystemHost();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            switch(msg) {
                case TwMSG.GetFirstFile:
                    data.Context = (IntPtr)1;
                    data.OutputName = "a";
                    data.FileType = (int)TwainFileType.Camera;
                    return TwRC.Success;
                case TwMSG.GetNextFile:
                    host.Status = TwCC.BadValue;
                    return TwRC.Failure;
                case TwMSG.GetClose:
                    host.Status = TwCC.FileNotFound;
                    return TwRC.Failure;
            }
            return TwRC.Failure;
        };
        var fileSystem = new TwainFileSystem(host);

        var exception = Assert.Throws<TwainException>(() => fileSystem.GetEntries());

        Assert.Equal(TwCC.BadValue, exception.ConditionCode);
        Assert.Equal(1, host.Count(TwMSG.GetClose));
    }

    [Fact]
    public void GetCameras_FiltersOutDirectoriesAndImages() {
        var host = new FakeFileSystemHost();
        var entries = new[] {
            new EntryData("camera", (int)TwainFileType.Camera),
            new EntryData("top", (int)TwainFileType.CameraTop),
            new EntryData("preview", (int)TwainFileType.CameraPreview),
            new EntryData("dir", (int)TwainFileType.Directory),
            new EntryData("image", (int)TwainFileType.Image)
        };
        var index = 0;
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            if(msg == TwMSG.GetFirstFile) {
                data.Context = (IntPtr)3;
            } else if(msg == TwMSG.GetNextFile) {
                if(index >= entries.Length) {
                    host.Status = TwCC.FileNotFound;
                    return TwRC.Failure;
                }
            } else if(msg == TwMSG.GetClose) {
                return TwRC.Success;
            } else {
                return TwRC.Failure;
            }

            var entry = entries[index++];
            data.Context = (IntPtr)3;
            data.OutputName = entry.Name;
            data.FileType = entry.FileType;
            return TwRC.Success;
        };
        var fileSystem = new TwainFileSystem(host);

        var cameras = fileSystem.GetCameras();

        Assert.Equal(2, cameras.Count);
        Assert.Equal("camera", cameras[0].Path);
        Assert.Equal("top", cameras[1].Path);
    }

    [Fact]
    public void Reset_ClearsContextWithoutContactingDataSource() {
        var host = new FakeFileSystemHost();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            data.Context = (IntPtr)5;
            data.OutputName = "first";
            data.FileType = (int)TwainFileType.Camera;
            return TwRC.Success;
        };
        var fileSystem = new TwainFileSystem(host);
        fileSystem.GetFirstFile();
        var invocationsBeforeReset = host.Invocations.Count;

        fileSystem.Reset();

        Assert.Equal(invocationsBeforeReset, host.Invocations.Count);
        var exception = Assert.Throws<TwainException>(() => fileSystem.GetNextFile());
        Assert.Equal(TwCC.SeqError, exception.ConditionCode);

        fileSystem.CloseContext();
        Assert.Equal(0, host.Count(TwMSG.GetClose));
    }

    [Fact]
    public void CloseContext_IsIdempotent() {
        var host = new FakeFileSystemHost();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            if(msg == TwMSG.GetFirstFile) {
                data.Context = (IntPtr)6;
                data.OutputName = "first";
                data.FileType = (int)TwainFileType.Camera;
                return TwRC.Success;
            }
            return TwRC.Success;
        };
        var fileSystem = new TwainFileSystem(host);
        fileSystem.GetFirstFile();

        fileSystem.CloseContext();
        fileSystem.CloseContext();

        Assert.Equal(1, host.Count(TwMSG.GetClose));
    }

    [Fact]
    public void CloseContext_WhenSourceClosed_ClearsStateWithoutInvoking() {
        var host = new FakeFileSystemHost();
        host.InvokeHandler = (TwDAT dat, TwMSG msg, ref TwFileSystemData data) => {
            data.Context = (IntPtr)8;
            data.OutputName = "first";
            data.FileType = (int)TwainFileType.Camera;
            return TwRC.Success;
        };
        var fileSystem = new TwainFileSystem(host);
        fileSystem.GetFirstFile();
        host.IsSourceOpen = false;

        fileSystem.CloseContext();

        Assert.Equal(0, host.Count(TwMSG.GetClose));
        Assert.Throws<TwainException>(() => fileSystem.GetNextFile());
    }

    [Fact]
    public void Twain32_FileSystem_IsLazyAndReturnsSameInstance() {
        using var twain = new Twain32();

        var fileSystem = twain.FileSystem;

        Assert.NotNull(fileSystem);
        Assert.Same(fileSystem, twain.FileSystem);
        Assert.False(fileSystem.IsSupported);
    }

    private static int OffsetOf(string fieldName) =>
        Marshal.OffsetOf(typeof(TwFileSystemData), fieldName).ToInt32();

    private readonly record struct EntryData(string Name, int FileType);

    private sealed class FakeFileSystemHost : ITwainFileSystemHost
    {
        public delegate TwRC InvokeHandlerDelegate(TwDAT dat, TwMSG msg, ref TwFileSystemData data);

        public bool IsSourceOpen { get; set; } = true;

        public TwCC Status { get; set; } = TwCC.Success;

        public Func<TwCap, object> CapHandler { get; set; }

        public InvokeHandlerDelegate InvokeHandler { get; set; }

        public List<(TwDAT Dat, TwMSG Msg)> Invocations { get; } = new();

        public object GetCap(TwCap cap) =>
            this.CapHandler != null ? this.CapHandler(cap) : throw new TwainException(TwCC.CapUnsupported, TwRC.Failure);

        public TwRC Invoke(TwDAT dat, TwMSG msg, ref TwFileSystemData data) {
            this.Invocations.Add((dat, msg));
            return this.InvokeHandler != null ? this.InvokeHandler(dat, msg, ref data) : TwRC.Failure;
        }

        public TwCC GetStatus() => this.Status;

        public int Count(TwMSG msg) {
            var count = 0;
            foreach(var invocation in this.Invocations) {
                if(invocation.Msg == msg) {
                    count++;
                }
            }
            return count;
        }
    }
}
