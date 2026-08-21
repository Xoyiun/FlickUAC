using IWshRuntimeLibrary;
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
            public string TheSelectedFilePathIs => Get("theSelectedFilePathIs");
            public string WhetherToDeleteThisTaskScheduler => Get("whetherToDeleteThisTaskScheduler");
            private string Get(string key)
            {
                return System.Windows.Application.Current.TryFindResource(key)?.ToString() ?? $"[{key}]";
            }
        }

        private void AddItemToTaskScheduler(string selectedFilePath)
        {
            MessageBoxResult askResult = MessageBox.Show(
                        $"{languageResource.Current.TheSelectedFilePathIs}\n{selectedFilePath}",
                        languageResource.Current.Message,
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);
            if (askResult == MessageBoxResult.Yes)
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
                    // 設定 schtasks 參數：
                    // /create : 建立任務
                    // /tn     : 任務名稱
                    // /tr     : 執行的檔案路徑 (用引號包裹避免路徑空格問題)
                    // /sc     : 觸發時機 (ONLOGON 代表登入時，但手動 /run 時不受限)
                    // /sd     : 開始日期
                    // /st     : 開始時間
                    // /rl     : 權限等級 (HIGHEST 代表以系統管理員權限執行)
                    // /f      : 強制覆蓋已存在同名任務
                    ProcessStartInfo startInfo = new ProcessStartInfo
                    {
                        FileName = "schtasks.exe",
                        Arguments = $"/create /tn \"\\FlickUAC\\TaskScheduler\\{taskName}\" /tr \"\\\"{selectedFilePath}\\\"\" /sc ONCE /sd {DateTime.Now.ToString("yyyy/MM/dd")} /st {DateTime.Now.ToString("HH:mm")} /rl HIGHEST /f",
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        RedirectStandardError = true,
                        StandardErrorEncoding = System.Text.Encoding.Default
                    };
                    bool isSuccess = false;
                    string errorMessage = string.Empty;

                    using (Process? proc = Process.Start(startInfo))
                    {
                        if (proc == null)
                        {
                            throw new Exception(languageResource.Current.CantExecuteSchtasks);
                        }
                        errorMessage = proc.StandardError.ReadToEnd().Trim();
                        proc.WaitForExit();
                        isSuccess = proc.ExitCode == 0;
                    }

                    if (isSuccess)
                    {
                        MessageBox.Show(
                            languageResource.Current.TaskSchedulerAdded,
                            languageResource.Current.Message,
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                        ReflashTaskSchedulerItem();
                    }
                    else
                    {
                        throw new Exception(errorMessage);
                    }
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
                // 第一階段：使用 cmd + findstr 快速抓出該資料夾下所有的 TaskName
                ProcessStartInfo findTasksInfo = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c schtasks /query /fo LIST | findstr /I \"{taskSchedulerPath}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    StandardOutputEncoding = System.Text.Encoding.Default
                };

                List<string> taskNames = new List<string>();

                using (Process? proc = Process.Start(findTasksInfo))
                {
                    if (proc != null)
                    {
                        string findOutput = proc.StandardOutput.ReadToEnd();
                        proc.WaitForExit();

                        if (proc.ExitCode == 0 && !string.IsNullOrWhiteSpace(findOutput))
                        {
                            string[] lines = findOutput.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                            foreach (string line in lines)
                            {
                                // 剖析出 TaskName 行（例如: "TaskName:  \FlickUAC\TaskScheduler\Task_MD5"）
                                if (line.Contains("TaskName:", StringComparison.OrdinalIgnoreCase))
                                {
                                    int colonIndex = line.IndexOf(':');
                                    if (colonIndex > 0)
                                    {
                                        string fullTaskName = line.Substring(colonIndex + 1).Trim();
                                        taskNames.Add(fullTaskName);
                                    }
                                }
                            }
                        }
                    }
                }

                // 第二階段：針對抓到的每個具體 TaskName 查詢詳細 list 資料
                foreach (string taskName in taskNames)
                {
                    ProcessStartInfo queryDetailInfo = new ProcessStartInfo
                    {
                        FileName = "schtasks.exe",
                        Arguments = $"/query /tn \"{taskName}\" /fo list /v",
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        StandardOutputEncoding = System.Text.Encoding.Default
                    };

                    using (Process? proc = Process.Start(queryDetailInfo))
                    {
                        if (proc == null) continue;

                        string output = proc.StandardOutput.ReadToEnd();
                        proc.WaitForExit();

                        if (proc.ExitCode == 0 && !string.IsNullOrWhiteSpace(output))
                        {
                            string[] lines = output.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                            string? targetLine = lines.FirstOrDefault(l => l.Contains("Task To Run:", StringComparison.OrdinalIgnoreCase));
                            if (!string.IsNullOrEmpty(targetLine))
                            {
                                string[] filePath = targetLine.Split('"');
                                string executablePath = string.Empty;
                                if (filePath.Length > 1)
                                {
                                    // 有成功切出雙引號內部的路徑
                                    executablePath = filePath[1].Trim();
                                }
                                else
                                {
                                    // 若路徑當初建立時沒有引號 (例如 Task To Run:  C:\Windows\notepad.exe)，則取冒號後面的完整字串
                                    int colonIndex = targetLine.IndexOf(':');
                                    if (colonIndex > 0)
                                    {
                                        executablePath = targetLine.Substring(colonIndex + 1).Trim();
                                    }
                                    if (colonIndex > 0)
                                    {
                                        executablePath = lines[9].Substring(colonIndex + 1).Trim();
                                    }
                                }

                                // 確認提取出來的路徑不為空，寫入清單
                                if (!string.IsNullOrEmpty(executablePath))
                                {
                                    hasValue = true;

                                    // 提取圖示
                                    ImageSource iconSource = GetBitmapSourceFromPath(executablePath);

                                    // 加入 DisplayItems 集合
                                    DisplayItems.Add(new UacItem
                                    {
                                        ItemPath = executablePath,
                                        Icon = iconSource,
                                        taskSchedulerName = taskName,
                                    });
                                }
                            }
                        }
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

                        WshShell shell = new WshShell();
                        IWshShortcut shortcut = (IWshShortcut)shell.CreateShortcut(shortcutPath);

                        // 捷徑目標指向 schtasks.exe 執行該任務
                        shortcut.TargetPath = "schtasks.exe";
                        shortcut.Arguments = $"/run /tn \"{item.taskSchedulerName}\"";

                        // 設定捷徑圖示為原始 .exe 的圖示
                        shortcut.IconLocation = $"{item.ItemPath}, 0";
                        shortcut.WorkingDirectory = System.IO.Path.GetDirectoryName(item.ItemPath);

                        shortcut.Save();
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

                        // 產生唯一且不含特殊字元的任務名稱
                        // 設定 schtasks 參數：
                        // /create : 建立任務
                        // /tn     : 任務名稱
                        // /tr     : 執行的檔案路徑 (用引號包裹避免路徑空格問題)
                        // /sc     : 觸發時機 (ONLOGON 代表登入時，但手動 /run 時不受限)
                        // /sd     : 開始日期
                        // /st     : 開始時間
                        // /rl     : 權限等級 (HIGHEST 代表以系統管理員權限執行)
                        // /f      : 強制覆蓋已存在同名任務
                        ProcessStartInfo startInfo = new ProcessStartInfo
                        {
                            FileName = "schtasks.exe",
                            Arguments = $"/delete /tn \"{item.taskSchedulerName}\" /f",
                            CreateNoWindow = true,
                            UseShellExecute = false,
                            RedirectStandardError = true,
                            StandardErrorEncoding = System.Text.Encoding.Default
                        };
                        bool isSuccess = false;
                        string errorMessage = string.Empty;

                        using (Process? proc = Process.Start(startInfo))
                        {
                            if (proc == null)
                            {
                                throw new Exception(languageResource.Current.CantExecuteSchtasks);
                            }
                            errorMessage = proc.StandardError.ReadToEnd().Trim();
                            proc.WaitForExit();
                            isSuccess = proc.ExitCode == 0;
                        }

                        if (isSuccess)
                        {
                            MessageBox.Show(
                                languageResource.Current.TaskSchedulerDeleted,
                                languageResource.Current.Message,
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);
                        }
                        else
                        {
                            throw new Exception(errorMessage);
                        }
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
                            AddItemToTaskScheduler(((IWshShortcut)new WshShell().CreateShortcut(file)).TargetPath);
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