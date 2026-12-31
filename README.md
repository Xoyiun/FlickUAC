# FlickUAC <sub>[English Version](#FlickUAC)</sub>
旨在透過簡單的方法，避開重複且無意義的使用者帳戶控制 UAC (User Account Control) 的權限提升請求。
---

## 對比展示

<table border="0">
  <tr>
    <td align="center"><b>未使用</b></td>
    <td align="center"><b>使用 FlickUAC 後</b></td>
  </tr>
  <tr>
    <td>
       <p align="center">
       <img src="https://github.com/user-attachments/assets/25c42eab-ec19-4599-83a0-df780a7c9d58" width="30%" title="開啟應用前" />
       <img src="https://github.com/user-attachments/assets/5e316e8f-d6ae-456e-979a-48a35a327794" width="30%" title="UAC" />
       <img src="https://github.com/user-attachments/assets/f91a81d2-4828-407a-bf8c-7bf7c34e7fd5" width="30%" title="開啟應用後" />
</p></td>
    <td><p align="center">
       <img src="https://github.com/user-attachments/assets/25c42eab-ec19-4599-83a0-df780a7c9d58" width="42%" title="開啟應用前" />
       <img src="https://github.com/user-attachments/assets/f91a81d2-4828-407a-bf8c-7bf7c34e7fd5" width="42%" title="開啟應用後" />
</p></td>
  </tr>
  <tr>
    <td>系統跳出 UAC 阻擋</td>
    <td>程式直接啟動無干擾</td>
  </tr>
</table>

> 效果須依應用實際請求權限而定

---

## 功能按鈕操作說明

### 1. 加入項目
* **作用**：手動建立 UAC 簡便授權流程。
* **用法**：點擊「加入」按鈕，在彈出的對話框中選取欲執行之 `.exe` 檔案或輸入特定指令路徑。確認後程式將在對應的註冊表路徑下建立對應的註冊表值。

### 2. 自動搜尋
* **作用**：自動搜尋能加入 UAC 簡便授權流程的程式。
* **目前支援**：
  * 明日方舟：終末地
  * 原神
  * 崩壞：星穹鐵道
  * 絕區零
  * 鳴潮
  * 無限大
  * 崩壞 3rd
  * 永劫無間
* **用法**：點擊「自動搜索」按鈕，授予管理員權限，確認檔案跟支援列表中的是否一致，確認後執行添加。

### 3. 批量刪除
* **作用**：從 UAC 簡便授權流程中移除選定項目。
* **用法**：在清單中選取一或多個項目後點擊「刪除」。程式將呼叫註冊表 API 執行刪除作業，並同步將其從 UI 清單中移除。

### 4. 批量查看詳細內容
* **作用**：檢視選定項目的詳細路徑、圖示資訊以及定位實體檔案。
* **用法**：
    * **內容預覽**：滑鼠停留在項目上會顯示完整路徑。
    * **檔案定位**：選取項目後點擊「位置」，程式將調用檔案總管，自動開啟資料夾並選中該實體檔案。

### 5. 批量建立捷徑
* **作用**：建立 UAC 簡便授權流程的捷徑。
* **用法**：跳轉至檔案總管並選取儲存捷徑的位置並保存捷徑以便快速開啟

### 6. 語言切換
* **作用**：切換介面顯示語言。
* **用法**：點擊語言切換按鈕。程式將即時從 `xaml` 語系檔案重新映射介面字串，實現 Runtime 狀態下的介面語系更換，無需重新啟動程式。

### 7. 啟動參數
* **作用**：啟動程式時附加自訂參數。
* **用法**：加入項目時可在視窗中輸入參數，不需要可留空；拖入捷徑時會自動帶入捷徑原有的參數。已加入的項目可選取後點擊「參數」修改。

---

## 技術規格
* 執行平台：Windows x64
* 目標框架：.NET 10.0
* 使用者介面：WPF (Windows Presentation Foundation)

## 部署與下載說明

為確保程式能正常啟動，請根據您的系統環境選擇對應的版本：

### 獨立版
* **適用對象**：一般使用者，或不確定電腦是否安裝 .NET 10 環境的系統。
* **說明**：此版本採用 Self-contained 部署，已包含 .NET 10 必要組件，檔案體積較大但具備最佳相容性。

### 標準版
* **適用對象**：已手動安裝 .NET 10 Runtime 的使用者。
* **說明**：檔案體積極小，依賴系統已存在的 .NET 環境，若環境版本不符則無法啟動。

## 操作安全性提示
本工具涉及對自動放行 UAC 權限的操作。在執行「批量刪除」或「加入項目」前，請務必確認操作目標符合您的預期。

# 一切歧異以繁體中文為準
---
# FlickUAC<a id="FlickUAC"></a>
Aims to bypass repetitive and meaningless User Account Control (UAC) elevation requests through a simple and straightforward approach.
---

## Comparison Demonstration

<table border="0">
  <tr>
    <td align="center"><b>Without FlickUAC</b></td>
    <td align="center"><b>With FlickUAC</b></td>
  </tr>
  <tr>
    <td>
       <p align="center">
       <img src="https://github.com/user-attachments/assets/25c42eab-ec19-4599-83a0-df780a7c9d58" width="30%" title="Before opening application" />
       <img src="https://github.com/user-attachments/assets/5e316e8f-d6ae-456e-979a-48a35a327794" width="30%" title="UAC Prompt" />
       <img src="https://github.com/user-attachments/assets/f91a81d2-4828-407a-bf8c-7bf7c34e7fd5" width="30%" title="After opening application" />
</p></td>
    <td><p align="center">
       <img src="https://github.com/user-attachments/assets/25c42eab-ec19-4599-83a0-df780a7c9d58" width="42%" title="Before opening application" />
       <img src="https://github.com/user-attachments/assets/f91a81d2-4828-407a-bf8c-7bf7c34e7fd5" width="42%" title="After opening application" />
</p></td>
  </tr>
  <tr>
    <td>System pops up UAC prompt and blocks execution</td>
    <td>Application launches directly without disruption</td>
  </tr>
</table>

> *Note: Actual behavior depends on the specific permissions requested by the application.*

---

## Control Button Instructions

### 1. Add Item
* **Function**: Manually setup a streamlined UAC authorization entry.
* **Usage**: Click the "Add" button, select the target `.exe` file or enter the specific command path in the pop-up dialog. Upon confirmation, the application will create the corresponding registry value under the designated registry path.

### 2. Auto Search
* **Function**: Automatically search for applications supported for streamlined UAC authorization.
* **Currently Supported**:
  * Arknights: Endfield
  * Genshin Impact
  * Honkai: Star Rail
  * Zenless Zone Zero
  * Wuthering Waves
  * Ananta (Project Mugen)
  * Honkai Impact 3rd
  * Naraka: Bladepoint
* **Usage**: Click the "Auto Search" button, grant administrator privileges, verify if the detected files match the supported list, and confirm to add them.

### 3. Batch Delete
* **Function**: Remove selected items from the streamlined UAC authorization flow.
* **Usage**: Select one or more items from the list and click "Delete". The application will invoke Registry APIs to perform the deletion and synchronously remove them from the UI list.

### 4. Batch View Details
* **Function**: Inspect the detailed paths and icon information of selected items, and locate physical files.
* **Usage**:
    * **Content Preview**: Hover the mouse over an item to display its full path.
    * **File Location**: Select an item and click "Location". The program will invoke Windows Explorer to automatically open the directory and select the physical file.

### 5. Batch Create Shortcut
* **Function**: Create shortcuts for the streamlined UAC authorization workflow.
* **Usage**: Navigate in Windows Explorer, select a destination folder, and save the shortcut for quick access.

### 6. Language Switch
* **Function**: Switch the display language of the interface.
* **Usage**: Click the language switch button. The application will dynamically remap UI strings from `xaml` localization files at runtime without requiring a restart.

### 7. Launch Arguments
* **Function**: Start the program with custom arguments.
* **Usage**: Enter arguments in the window shown when adding an item, or leave it empty. Dropping a shortcut fills in the shortcut's own arguments. For existing items, select them and click "Arguments".

---

## Technical Specifications
* Platform: Windows x64
* Target Framework: .NET 10.0
* User Interface: WPF (Windows Presentation Foundation)

## Deployment & Download Guide

To ensure proper startup, please select the appropriate version based on your system environment:

### Self-Contained Version
* **Target Audience**: General users or systems where .NET 10 installation status is uncertain.
* **Description**: Built using Self-contained deployment, including all necessary .NET 10 components. Although larger in file size, it offers the best compatibility out of the box.

### Framework-Dependent Version
* **Target Audience**: Users who have already manually installed the .NET 10 Runtime.
* **Description**: Extremely small file size that relies on the system's existing .NET environment. It will fail to launch if the environment version is missing or mismatched.

## Safety & Security Notice
This utility modifies UAC elevation bypass configurations. Prior to executing "Batch Delete" or "Add Item", please make sure that the target entries meet your intended expectations.

# In case of any discrepancy, the Traditional Chinese version shall prevail.
