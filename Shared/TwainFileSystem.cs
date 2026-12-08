using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;

#if TWAINX
using TwainEnumeration = Saraff.TwainX.TwainX.Enumeration;
namespace Saraff.TwainX {
#else
using TwainEnumeration = Saraff.Twain.Twain32.Enumeration;
namespace Saraff.Twain {
#endif

    /// <summary>
    /// Describes the type of an entry returned by <see cref="TwainFileSystem"/>.
    /// <para xml:lang="ru">Описывает тип записи, возвращаемой <see cref="TwainFileSystem"/>.</para>
    /// </summary>
    public enum TwainFileType {

        /// <summary>
        /// A camera (TWFY_CAMERA).
        /// <para xml:lang="ru">Камера (TWFY_CAMERA).</para>
        /// </summary>
        Camera = 0,

        /// <summary>
        /// The top camera of a stereo device (TWFY_CAMERATOP).
        /// <para xml:lang="ru">Верхняя камера стереоустройства (TWFY_CAMERATOP).</para>
        /// </summary>
        CameraTop = 1,

        /// <summary>
        /// The bottom camera of a stereo device (TWFY_CAMERABOTTOM).
        /// <para xml:lang="ru">Нижняя камера стереоустройства (TWFY_CAMERABOTTOM).</para>
        /// </summary>
        CameraBottom = 2,

        /// <summary>
        /// A camera preview stream (TWFY_CAMERAPREVIEW).
        /// <para xml:lang="ru">Поток предварительного просмотра камеры (TWFY_CAMERAPREVIEW).</para>
        /// </summary>
        CameraPreview = 3,

        /// <summary>
        /// A domain (TWFY_DOMAIN).
        /// <para xml:lang="ru">Домен (TWFY_DOMAIN).</para>
        /// </summary>
        Domain = 4,

        /// <summary>
        /// A host (TWFY_HOST).
        /// <para xml:lang="ru">Хост (TWFY_HOST).</para>
        /// </summary>
        Host = 5,

        /// <summary>
        /// A directory (TWFY_DIRECTORY).
        /// <para xml:lang="ru">Каталог (TWFY_DIRECTORY).</para>
        /// </summary>
        Directory = 6,

        /// <summary>
        /// An image (TWFY_IMAGE).
        /// <para xml:lang="ru">Изображение (TWFY_IMAGE).</para>
        /// </summary>
        Image = 7,

        /// <summary>
        /// An unknown entry type.
        /// <para xml:lang="ru">Неизвестный тип записи.</para>
        /// </summary>
        Unknown = 8
    }

    /// <summary>
    /// Represents an entry returned by the TWAIN <c>DAT_FILESYSTEM</c> operations.
    /// <para xml:lang="ru">Представляет запись, возвращаемую операциями TWAIN <c>DAT_FILESYSTEM</c>.</para>
    /// </summary>
    public sealed class TwainFileSystemEntry {

        internal TwainFileSystemEntry(TwFileSystemData data) {
            this.Path = data.OutputName;
            this.FileType = (TwainFileType)data.FileType;
            this.IsCamera =
                this.FileType == TwainFileType.Camera ||
                this.FileType == TwainFileType.CameraTop ||
                this.FileType == TwainFileType.CameraBottom;
            this.Size = data.Size;
            this.FreeSpace = data.FreeSpace;
            this.NewImageSize = data.NewImageSize;
            this.NumberOfFiles = data.NumberOfFiles;
            this.NumberOfSnippets = data.NumberOfSnippets;
            this.DeviceGroupMask = data.DeviceGroupMask;
            this.CreateTimeDate = data.CreateTimeDate;
            this.ModifiedTimeDate = data.ModifiedTimeDate;
        }

        /// <summary>
        /// Gets the path of the entry (the TWAIN <c>OutputName</c> field).
        /// <para xml:lang="ru">Возвращает путь записи (поле TWAIN <c>OutputName</c>).</para>
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Gets the type of the entry.
        /// <para xml:lang="ru">Возвращает тип записи.</para>
        /// </summary>
        public TwainFileType FileType { get; }

        /// <summary>
        /// Gets a value indicating whether the entry is a capture camera.
        /// <para xml:lang="ru">Возвращает значение, указывающее, является ли запись камерой захвата (без preview-устройства).</para>
        /// </summary>
        public bool IsCamera { get; }

        /// <summary>
        /// Gets the size of the entry in bytes.
        /// <para xml:lang="ru">Возвращает размер записи в байтах.</para>
        /// </summary>
        public uint Size { get; }

        /// <summary>
        /// Gets the free space available on the device.
        /// <para xml:lang="ru">Возвращает доступное на устройстве свободное пространство.</para>
        /// </summary>
        public uint FreeSpace { get; }

        /// <summary>
        /// Gets the size of a new image.
        /// <para xml:lang="ru">Возвращает размер нового изображения.</para>
        /// </summary>
        public int NewImageSize { get; }

        /// <summary>
        /// Gets the number of files.
        /// <para xml:lang="ru">Возвращает количество файлов.</para>
        /// </summary>
        public uint NumberOfFiles { get; }

        /// <summary>
        /// Gets the number of snippets.
        /// <para xml:lang="ru">Возвращает количество фрагментов.</para>
        /// </summary>
        public uint NumberOfSnippets { get; }

        /// <summary>
        /// Gets the device group mask.
        /// <para xml:lang="ru">Возвращает маску групп устройств.</para>
        /// </summary>
        public uint DeviceGroupMask { get; }

        /// <summary>
        /// Gets the creation date and time.
        /// <para xml:lang="ru">Возвращает дату и время создания.</para>
        /// </summary>
        public string CreateTimeDate { get; }

        /// <summary>
        /// Gets the last modification date and time.
        /// <para xml:lang="ru">Возвращает дату и время последнего изменения.</para>
        /// </summary>
        public string ModifiedTimeDate { get; }
    }

    /// <summary>
    /// The TWAIN <c>TW_FILESYSTEM</c> structure.
    /// <para xml:lang="ru">Структура TWAIN <c>TW_FILESYSTEM</c>.</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 2, CharSet = CharSet.Ansi)]
    internal sealed class TwFileSystemData {

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string InputName = string.Empty;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string OutputName = string.Empty;

        public IntPtr Context;

        public int Recursive;

        public int FileType;

        public uint Size;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 34)]
        public string CreateTimeDate = string.Empty;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 34)]
        public string ModifiedTimeDate = string.Empty;

        public uint FreeSpace;

        public int NewImageSize;

        public uint NumberOfFiles;

        public uint NumberOfSnippets;

        public uint DeviceGroupMask;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 508)]
        public byte[] Reserved = new byte[508];
    }

    /// <summary>
    /// Provides the data source operations required by <see cref="TwainFileSystem"/>.
    /// <para xml:lang="ru">Предоставляет операции источника данных, необходимые <see cref="TwainFileSystem"/>.</para>
    /// </summary>
    internal interface ITwainFileSystemHost {

        /// <summary>
        /// Gets a value indicating whether the data source is open.
        /// <para xml:lang="ru">Возвращает значение, указывающее, открыт ли источник данных.</para>
        /// </summary>
        bool IsSourceOpen { get; }

        /// <summary>
        /// Gets the value of the specified capability.
        /// <para xml:lang="ru">Возвращает значение указанной возможности.</para>
        /// </summary>
        object GetCap(TwCap cap);

        /// <summary>
        /// Invokes the data source manager.
        /// <para xml:lang="ru">Вызывает менеджер источников данных.</para>
        /// </summary>
        TwRC Invoke(TwDAT dat, TwMSG msg, ref TwFileSystemData data);

        /// <summary>
        /// Gets the current TWAIN condition code.
        /// <para xml:lang="ru">Возвращает текущий код состояния TWAIN.</para>
        /// </summary>
        TwCC GetStatus();
    }

    /// <summary>
    /// Provides access to the TWAIN <c>DG_CONTROL / DAT_FILESYSTEM</c> operations.
    /// <para xml:lang="ru">Предоставляет доступ к операциям TWAIN <c>DG_CONTROL / DAT_FILESYSTEM</c>.</para>
    /// </summary>
    public sealed class TwainFileSystem {
        private readonly ITwainFileSystemHost _host;
        private TwFileSystemData _context;
        private bool _contextActive;

        internal TwainFileSystem(ITwainFileSystemHost host) {
            this._host = host ?? throw new ArgumentNullException(nameof(host));
        }

        /// <summary>
        /// Gets a value indicating whether the data source supports <c>DAT_FILESYSTEM</c>.
        /// <para xml:lang="ru">Возвращает значение, указывающее, поддерживает ли источник данных <c>DAT_FILESYSTEM</c>.</para>
        /// </summary>
        public bool IsSupported {
            get {
                if(!this._host.IsSourceOpen) {
                    return false;
                }
                try {
                    return TwainFileSystem._ContainsFileSystem(this._host.GetCap(TwCap.SupportedDats));
                } catch(TwainException) {
                    return false;
                }
            }
        }

        /// <summary>
        /// Changes the current directory and returns its canonical name.
        /// <para xml:lang="ru">Изменяет текущий каталог и возвращает его каноническое имя.</para>
        /// </summary>
        /// <param name="path">The directory to change to.<para xml:lang="ru">Каталог, на который нужно перейти.</para></param>
        /// <returns>The canonical name of the directory.<para xml:lang="ru">Каноническое имя каталога.</para></returns>
        public string ChangeDirectory(string path) {
            if(path == null) {
                throw new ArgumentNullException(nameof(path));
            }
            TwFileSystemData _data = new TwFileSystemData { InputName = path };
            this._Invoke(TwMSG.ChangeDirectory, ref _data);
            return _data.OutputName;
        }

        /// <summary>
        /// Returns information about a file, directory, or the current browse context.
        /// <para xml:lang="ru">Возвращает сведения о файле, каталоге или текущем контексте перебора.</para>
        /// </summary>
        /// <param name="path">The path to query; an empty or <see langword="null"/> value uses the current context.<para xml:lang="ru">Путь для запроса; пустое или <see langword="null"/> значение использует текущий контекст.</para></param>
        /// <returns>The entry information.<para xml:lang="ru">Сведения о записи.</para></returns>
        public TwainFileSystemEntry GetInfo(string path = null) {
            TwFileSystemData _data = new TwFileSystemData();
            if(string.IsNullOrEmpty(path)) {
                if(!this._contextActive) {
                    throw new TwainException(TwCC.SeqError, TwRC.Failure);
                }
                _data.Context = this._context.Context;
            } else {
                _data.InputName = path;
            }
            this._Invoke(TwMSG.GetInfo, ref _data);
            return new TwainFileSystemEntry(_data);
        }

        /// <summary>
        /// Starts enumerating the entries of the current directory and returns the first entry.
        /// <para xml:lang="ru">Начинает перебор записей текущего каталога и возвращает первую запись.</para>
        /// </summary>
        /// <returns>The first entry, or <see langword="null"/> if the directory is empty.<para xml:lang="ru">Первая запись или <see langword="null"/>, если каталог пуст.</para></returns>
        public TwainFileSystemEntry GetFirstFile() {
            if(this._contextActive) {
                throw new TwainException(TwCC.SeqError, TwRC.Failure);
            }
            TwFileSystemData _data = new TwFileSystemData();
            try {
                this._Invoke(TwMSG.GetFirstFile, ref _data);
            } catch(TwainException _ex) when(_ex.ConditionCode == TwCC.FileNotFound) {
                return null;
            }
            this._context = _data;
            this._contextActive = true;
            return new TwainFileSystemEntry(_data);
        }

        /// <summary>
        /// Returns the next entry of the current enumeration.
        /// <para xml:lang="ru">Возвращает следующую запись текущего перебора.</para>
        /// </summary>
        /// <returns>The next entry, or <see langword="null"/> if the list is exhausted.<para xml:lang="ru">Следующая запись или <see langword="null"/>, если список исчерпан.</para></returns>
        public TwainFileSystemEntry GetNextFile() {
            if(!this._contextActive) {
                throw new TwainException(TwCC.SeqError, TwRC.Failure);
            }
            TwFileSystemData _data = new TwFileSystemData { Context = this._context.Context };
            try {
                this._Invoke(TwMSG.GetNextFile, ref _data);
            } catch(TwainException _ex) when(_ex.ConditionCode == TwCC.FileNotFound) {
                return null;
            }
            this._context = _data;
            return new TwainFileSystemEntry(_data);
        }

        /// <summary>
        /// Closes the current browse context. This method is idempotent.
        /// <para xml:lang="ru">Закрывает текущий контекст перебора. Метод идемпотентен.</para>
        /// </summary>
        public void CloseContext() {
            if(!this._contextActive) {
                return;
            }
            try {
                if(this._host.IsSourceOpen) {
                    TwFileSystemData _data = new TwFileSystemData { Context = this._context.Context };
                    this._Invoke(TwMSG.GetClose, ref _data);
                }
            } finally {
                this._context = null;
                this._contextActive = false;
            }
        }

        /// <summary>
        /// Enumerates all entries of the current directory and closes the browse context.
        /// <para xml:lang="ru">Перечисляет все записи текущего каталога и закрывает контекст перебора.</para>
        /// </summary>
        /// <returns>The entries of the current directory.<para xml:lang="ru">Записи текущего каталога.</para></returns>
        public IReadOnlyList<TwainFileSystemEntry> GetEntries() {
            if(this._contextActive) {
                throw new TwainException(TwCC.SeqError, TwRC.Failure);
            }

            List<TwainFileSystemEntry> _entries = new List<TwainFileSystemEntry>();
            bool _hasOriginalError = false;
            try {
                TwainFileSystemEntry _entry = this.GetFirstFile();
                if(_entry == null) {
                    return _entries.AsReadOnly();
                }
                _entries.Add(_entry);
                while((_entry = this.GetNextFile()) != null) {
                    _entries.Add(_entry);
                }
                return _entries.AsReadOnly();
            } catch {
                _hasOriginalError = true;
                throw;
            } finally {
                if(this._contextActive) {
                    try {
                        this.CloseContext();
                    } catch(Exception) when(_hasOriginalError) {
                    }
                }
            }
        }

        /// <summary>
        /// Returns only the camera entries of the current directory.
        /// <para xml:lang="ru">Возвращает только записи камер текущего каталога.</para>
        /// </summary>
        /// <returns>The camera entries.<para xml:lang="ru">Записи камер.</para></returns>
        public IReadOnlyList<TwainFileSystemEntry> GetCameras() {
            List<TwainFileSystemEntry> _cameras = new List<TwainFileSystemEntry>();
            foreach(TwainFileSystemEntry _entry in this.GetEntries()) {
                if(_entry.IsCamera) {
                    _cameras.Add(_entry);
                }
            }
            return _cameras.AsReadOnly();
        }

        /// <summary>
        /// Clears the browse context without contacting the data source.
        /// <para xml:lang="ru">Очищает контекст перебора без обращения к источнику данных.</para>
        /// </summary>
        internal void Reset() {
            this._context = null;
            this._contextActive = false;
        }

        private void _Invoke(TwMSG msg, ref TwFileSystemData data) {
            if(!this._host.IsSourceOpen) {
                throw new InvalidOperationException("The data source is not open. Источник данных не открыт.");
            }
            TwRC _rc = this._host.Invoke(TwDAT.FileSystem, msg, ref data);
            if(_rc != TwRC.Success) {
                TwCC _cc = this._host.GetStatus();
                throw new TwainException(_cc, _rc);
            }
        }

        private static bool _ContainsFileSystem(object value) {
            if(value == null) {
                return false;
            }
            if(value is TwainEnumeration _enumeration) {
                for(int i = 0; i < _enumeration.Count; i++) {
                    if(TwainFileSystem._IsFileSystemValue(_enumeration[i])) {
                        return true;
                    }
                }
                return false;
            }
            if(value is IEnumerable _enumerable && !(value is string)) {
                foreach(object _item in _enumerable) {
                    if(TwainFileSystem._IsFileSystemValue(_item)) {
                        return true;
                    }
                }
                return false;
            }
            return TwainFileSystem._IsFileSystemValue(value);
        }

        private static bool _IsFileSystemValue(object value) {
            if(value == null) {
                return false;
            }
            try {
                return Convert.ToUInt32(value, CultureInfo.InvariantCulture) == (ushort)TwDAT.FileSystem;
            } catch {
                return false;
            }
        }
    }

#if TWAINX
    public sealed partial class TwainX : ITwainFileSystemHost {
#else
    public sealed partial class Twain32 : ITwainFileSystemHost {
#endif
        private TwainFileSystem _fileSystem;

        /// <summary>
        /// Gets the TWAIN <c>DG_CONTROL / DAT_FILESYSTEM</c> interface.
        /// <para xml:lang="ru">Возвращает интерфейс TWAIN <c>DG_CONTROL / DAT_FILESYSTEM</c>.</para>
        /// </summary>
        [Browsable(false)]
        public TwainFileSystem FileSystem => this._fileSystem ?? (this._fileSystem = new TwainFileSystem(this));

        bool ITwainFileSystemHost.IsSourceOpen => this._session.IsDsOpen;

        object ITwainFileSystemHost.GetCap(TwCap cap) => this.GetCap(cap);

        TwCC ITwainFileSystemHost.GetStatus() => this._GetTwainStatus();

        TwRC ITwainFileSystemHost.Invoke(TwDAT dat, TwMSG msg, ref TwFileSystemData data) {
            this._CheckThread();
            if(!this._session.IsDsOpen) {
                throw new InvalidOperationException("The data source is not open. Источник данных не открыт.");
            }
            return this._dsmEntry.DsInvoke(this._AppId, this._srcds, TwDG.Control, dat, msg, ref data);
        }
    }
}
