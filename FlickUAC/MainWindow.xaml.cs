using WindowsShortcutFactory;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FlickUAC
{
    public partial class MainWindow : Window
    {
        private static readonly string taskSchedulerPath = @"\FlickUAC\TaskScheduler";
        string[] supportedLanguages = { "en-US", "zh-CN", "zh-TW" };
        string[] autoSeachProcessName = {
        "Endfield",        // 明日方舟：終末地
        "GenshinImpact",   // 原神
        "YuanShen",        // 原神 (陸版)
        "StarRail",        // 崩壞：星穹鐵道
        "ZenlessZoneZero", // 絕區零
        "Wuthering Waves", // 鳴潮
        "Project_Mugen",   // 代號：無限
        "BH3",             // 崩壞 3rd
        "Naraka"           // 永劫無間
        };
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName([In] IntPtr hProcess, [In] int dwFlags, [Out] StringBuilder lpExeName, [In, Out] ref int lpdwSize);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint processAccess, bool bInheritHandle, int processId);
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]

        private static extern bool CloseHandle(IntPtr hObject);

        public class UacItem : INotifyPropertyChanged
        {
            public required string ItemPath { get; set; }
            public required ImageSource Icon { get; set; }

            public required string taskSchedulerName { get; set; }

            public string Arguments { get; set; } = "";

            public string DisplayText => Arguments.Length > 0 ? $"{ItemPath} {Arguments}" : ItemPath;

            public event PropertyChangedEventHandler? PropertyChanged;
            protected void OnPropertyChanged([CallerMemberName] string? name = null)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            }
        }
        public class LanguageItem
        {
            public required string Code { get; set; }
            public required string NativeName { get; set; }
        }
        public ObservableCollection<UacItem> DisplayItems { get; set; } = new();

        public class languageResource
        {
            public static languageResource Current { get; } = new languageResource();
            public string CantExecuteSchtasks => Get("cantExecuteSchtasks");
            public string Error => Get("error");
            public string Message => Get("message");
            public string NoActionTaken => Get("noActionTaken");
            public string ReFlash => Get("ReFlash");
            public string TaskSchedulerAdded => Get("taskSchedulerAdded");
            public string TaskSchedulerDeleted => Get("taskSchedulerDeleted");
            public string taskSchedulerExistedWhetherCover => Get("taskSchedulerExistedWhetherCover");
            public string WhetherToDeleteThisTaskScheduler => Get("whetherToDeleteThisTaskScheduler");
            private string Get(string key)
            {
                return System.Windows.Application.Current.TryFindResource(key)?.ToString() ?? $"[{key}]";
            }
        }

        private static dynamic ConnectScheduler()
        {
            Type type = Type.GetTypeFromProgID("Schedule.Service", throwOnError: true)!;
            dynamic service = Activator.CreateInstance(type)!;
            service.Connect();
            return service;
        }

        /// <summary>讓使用者確認路徑並編輯參數，取消時回傳 null。</summary>
        private string? AskArguments(string executablePath, string arguments)
        {
            var window = new ArgumentsWindow(executablePath, arguments) { Owner = this };
            return window.ShowDialog() == true ? window.Arguments : null;
        }

        private void AddItemToTaskScheduler(string selectedFilePath, string initialArguments = "")
        {
            if (initialArguments.Length == 0)
            {
                // 覆蓋既有項目時帶入原本的參數，避免遺失
                initialArguments = DisplayItems.FirstOrDefault(item => item.ItemPath == selectedFilePath)?.Arguments ?? "";
            }
            string? arguments = AskArguments(selectedFilePath, initialArguments);
            if (arguments != null)
            {
                try
                {
                    string filePath = System.IO.Path.GetFileNameWithoutExtension(selectedFilePath);
                    string pathMD5 = Convert.ToHexString(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(selectedFilePath)));
                    string taskName = $"FlickUAC_{filePath}_{pathMD5}";// 產生唯一且不含特殊字元的任務名稱
                    if (DisplayItems.Any(item => item.ItemPath == selectedFilePath))
                    {
                        if (MessageBox.Show(languageResource.Current.taskSchedulerExistedWhetherCover, languageResource.Current.Message, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.No)
                        {
                            MessageBox.Show(languageResource.Current.NoActionTaken, languageResource.Current.Message, MessageBoxButton.OK, MessageBoxImage.Information);
                            return;
                        }
                    }
                    dynamic service = ConnectScheduler();
                    dynamic definition = service.NewTask(0);
                    definition.Principal.RunLevel = 1;  // 以最高權限執行
                    definition.Principal.LogonType = 3; // 僅在使用者登入時執行
                    definition.Settings.DisallowStartIfOnBatteries = false;
                    definition.Settings.StopIfGoingOnBatteries = false;
                    definition.Settings.ExecutionTimeLimit = "PT0S"; // 不限制執行時間
                    definition.Settings.Priority = 4; // 標準優先權 (預設 7 為低於標準)

                    dynamic action = definition.Actions.Create(0); // 0 = 執行程式
                    action.Path = selectedFilePath;
                    action.Arguments = arguments;
                    action.WorkingDirectory = System.IO.Path.GetDirectoryName(selectedFilePath);

                    // 6 = 建立或覆蓋，3 = 使用目前登入者的權杖
                    service.GetFolder(@"\").RegisterTaskDefinition(
                        $@"{taskSchedulerPath}\{taskName}", definition, 6, null, null, 3);

                    MessageBox.Show(
                        languageResource.Current.TaskSchedulerAdded,
                        languageResource.Current.Message,
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, languageResource.Current.Error, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show(languageResource.Current.NoActionTaken, languageResource.Current.Message, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            ReflashTaskSchedulerItem();
        }

        private void ChangeLanguage(string languageCode)
        {
            string uriPath = $"/Resource/Language/{languageCode}.xaml";
            Uri uri = new Uri(uriPath, UriKind.Relative);
            try
            {
                ResourceDictionary newDict = new ResourceDictionary { Source = uri };
                Collection<ResourceDictionary> mergedDicts = Application.Current.Resources.MergedDictionaries;
                for (int i = mergedDicts.Count - 1; i >= 0; i--)
                {
                    if (mergedDicts[i].Source != null && mergedDicts[i].Source.OriginalString.Contains("/Language/"))
                    {
                        mergedDicts.RemoveAt(i);
                    }
                }
                mergedDicts.Add(newDict);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Loading language resource failed: {ex.Message}");
            }
        }

        private string GetExecutablePath(int processId)
        {
            StringBuilder buffer = new StringBuilder(1024);
            int size = buffer.Capacity;
            IntPtr hProcess = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
            if (hProcess != IntPtr.Zero)
            {
                try
                {
                    if (QueryFullProcessImageName(hProcess, 0, buffer, ref size))
                    {
                        return buffer.ToString();
                    }
                }
                finally
                {
                    CloseHandle(hProcess);
                }
            }
            return "";
        }

        private bool ReflashTaskSchedulerItem()
        {
            bool hasValue = false;
            DisplayItems.Clear();

            try
            {
                // 透過 COM API 讀取，不解析 schtasks 的文字輸出 (其語言會隨系統字碼頁改變)
                dynamic? folder = null;
                try
                {
                    folder = ConnectScheduler().GetFolder(taskSchedulerPath);
                }
                catch (System.IO.IOException)
                {
                    // 尚未加入過任何項目，資料夾不存在
                }

                if (folder != null)
                {
                    foreach (dynamic task in folder.GetTasks(0))
                    {
                        dynamic actions = task.Definition.Actions;
                        // 索引從 1 開始；Type 0 = 執行程式
                        if (actions.Count == 0 || (int)actions[1].Type != 0) continue;

                        string executablePath = ((string)actions[1].Path).Trim().Trim('"');
                        if (string.IsNullOrEmpty(executablePath)) continue;

                        hasValue = true;
                        DisplayItems.Add(new UacItem
                        {
                            ItemPath = executablePath,
                            Icon = GetBitmapSourceFromPath(executablePath),
                            taskSchedulerName = (string)task.Path,
                            Arguments = ((string?)actions[1].Arguments ?? "").Trim(),
                        });
                    }
                }

                ItemList.ItemsSource = DisplayItems;
                ItemList.UnselectAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, languageResource.Current.Error, MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return hasValue;
        }

        // 輔助：提取圖示並釋放 Win32 Handle
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);
        private ImageSource GetBitmapSourceFromPath(string path)
        {
            try
            {
                using (var icon = System.Drawing.Icon.ExtractAssociatedIcon(path))
                {
                    if (icon != null)
                    {
                        ImageSource bs = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                            icon.Handle,
                            System.Windows.Int32Rect.Empty,
                            System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());

                        DestroyIcon(icon.Handle);
                        return bs;
                    }
                }
            }
            catch { }

            using (var defaultIcon = System.Drawing.SystemIcons.Application)
            {
                ImageSource bs = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                    defaultIcon.Handle,
                    System.Windows.Int32Rect.Empty,
                    System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());

                DestroyIcon(defaultIcon.Handle);
                return bs;
            }
        }

        public MainWindow()
        {
            InitializeComponent();
            List<LanguageItem> languages = supportedLanguages.Select(code =>
            {
                string nativeName;
                try
                {
                    nativeName = new CultureInfo(code).NativeName;
                }
                catch
                {
                    nativeName = code;
                }
                return new LanguageItem { Code = code, NativeName = nativeName };
            }).ToList();
            LanguageMenu.ItemsSource = languages;
            LanguageMenu.DisplayMemberPath = "NativeName";
            LanguageMenu.SelectedValuePath = "Code";
            string sysLang = CultureInfo.CurrentUICulture.Name;
            if (supportedLanguages.Contains(sysLang))
            {
                LanguageMenu.SelectedValue = sysLang;
            }
            else
            {
                LanguageMenu.SelectedIndex = 0;
            }
            ReflashTaskSchedulerItem();
        }

        private void AddLink_Click(object sender, RoutedEventArgs e)
        {
            var selectedItems = ItemList.SelectedItems.Cast<UacItem>().ToList();

            if (selectedItems.Count == 0) return;
            foreach (var item in selectedItems)
            {
                try
                {
                    string safeFileName = System.IO.Path.GetFileNameWithoutExtension(item.ItemPath);

                    // 設定另存新檔對話方塊
                    var saveFileDialog = new Microsoft.Win32.SaveFileDialog
                    {
                        FileName = $"{safeFileName} (No UAC)",
                        DefaultExt = ".lnk",
                        Filter = "快捷方式 (*.lnk)|*.lnk|所有檔案 (*.*)|*.*"
                    };

                    // 開啟檔案總管儲存視窗
                    if (saveFileDialog.ShowDialog() == true)
                    {
                        string shortcutPath = saveFileDialog.FileName;

                        using var shortcut = new WindowsShortcut
                        {
                            Path = "schtasks.exe",
                            Arguments = $"/run /tn \"{item.taskSchedulerName}\"",// 捷徑目標指向 schtasks.exe 執行該任務
                            IconLocation = $"{item.ItemPath}, 0", // 設定捷徑圖示為原始 .exe 的圖示
                            WorkingDirectory = System.IO.Path.GetDirectoryName(item.ItemPath)
                        };
                        shortcut.Save(shortcutPath);

                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, languageResource.Current.Error, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void AutoSearch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                foreach (var processName in autoSeachProcessName)
                {
                    Process[] processes = Process.GetProcessesByName(processName);

                    foreach (var item in processes)
                    {
                        try
                        {
                            string path = GetExecutablePath(item.Id);
                            if (!string.IsNullOrEmpty(path))
                            {
                                AddItemToTaskScheduler(path);
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"{item.ProcessName}:\n{ex.Message}", languageResource.Current.Error, MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                        finally
                        {
                            item.Dispose();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, languageResource.Current.Message, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ItemAdd_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var openFileDialog = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "Executables (*.exe)|*.exe|All files (*.*)|*.*",
                };
                if (openFileDialog.ShowDialog() == true)
                {
                    string selectedFilePath = openFileDialog.FileName;
                    AddItemToTaskScheduler(selectedFilePath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, languageResource.Current.Message, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ItemArguments_Click(object sender, RoutedEventArgs e)
        {
            var selectedItems = ItemList.SelectedItems.Cast<UacItem>().ToList();

            if (selectedItems.Count == 0) return;
            foreach (var item in selectedItems)
            {
                string? arguments = AskArguments(item.ItemPath, item.Arguments);
                if (arguments == null || arguments == item.Arguments) continue;
                try
                {
                    dynamic folder = ConnectScheduler().GetFolder(@"\");
                    dynamic definition = folder.GetTask(item.taskSchedulerName).Definition;
                    dynamic actions = definition.Actions;
                    dynamic action = actions[1];
                    action.Arguments = arguments;
                    // 6 = 建立或覆蓋，3 = 使用目前登入者的權杖
                    folder.RegisterTaskDefinition(item.taskSchedulerName, definition, 6, null, null, 3);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, languageResource.Current.Error, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            ReflashTaskSchedulerItem();
        }

        private void ItemDelete_Click(object sender, RoutedEventArgs e)
        {
            var selectedItems = ItemList.SelectedItems.Cast<UacItem>().ToList();

            if (selectedItems.Count == 0) return;
            foreach (var item in selectedItems)
            {
                string message = $"{languageResource.Current.WhetherToDeleteThisTaskScheduler}\n{item.ItemPath}";
                if (MessageBox.Show(message, languageResource.Current.Message, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    try
                    {

                        ConnectScheduler().GetFolder(@"\").DeleteTask(item.taskSchedulerName, 0);
                        MessageBox.Show(
                            languageResource.Current.TaskSchedulerDeleted,
                            languageResource.Current.Message,
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, languageResource.Current.Error, MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                    ReflashTaskSchedulerItem();
                }
            }
        }

        private void ItemList_SelectedCellsChanged(object sender, SelectedCellsChangedEventArgs e)
        {
            int selectedCount = ItemList.SelectedItems.Count;
            ItemArguments.IsEnabled = selectedCount > 0;
            ItemDelete.IsEnabled = selectedCount > 0;
            ItemLocation.IsEnabled = selectedCount > 0;
        }

        private void ItemLocation_Click(object sender, RoutedEventArgs e)
        {
            var selectedItems = ItemList.SelectedItems.Cast<UacItem>().ToList();
            foreach (var item in selectedItems)
            {
                try
                {
                    Process.Start("explorer.exe", $"/select,\"{item.ItemPath}\"");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, languageResource.Current.Error, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void LanguageMenu_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LanguageMenu.SelectedValue is string selectedCode)
            {
                ChangeLanguage(selectedCode);
            }
        }

        private void Window_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = DragDropEffects.None;
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.All(f => System.IO.Path.GetExtension(f).Equals(".exe", StringComparison.OrdinalIgnoreCase) || System.IO.Path.GetExtension(f).Equals(".lnk", StringComparison.OrdinalIgnoreCase)))
                    e.Effects = DragDropEffects.Copy;
            }
            e.Handled = true;
        }

        private void Window_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                foreach (string file in files)
                {
                    if (System.IO.Path.GetExtension(file).Equals(".lnk", StringComparison.OrdinalIgnoreCase))
                    {
                        try
                        {
                            using var shortcut = WindowsShortcut.Load(file);
                            if (!string.IsNullOrEmpty(shortcut.Path))
                            {
                                AddItemToTaskScheduler(shortcut.Path, shortcut.Arguments?.Trim() ?? string.Empty);
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(ex.Message, languageResource.Current.Error, MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    else
                        AddItemToTaskScheduler(file);
                }
            }
        }
    }
}