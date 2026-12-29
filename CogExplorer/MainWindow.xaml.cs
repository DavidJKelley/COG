// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CogExplorer.Views;
using CogExplorerCore;
using CogSdk.Client;
using CogSdk.Crypto;
using CogSdk.Models;
using CogExplorer.Theming;
using Microsoft.Extensions.Configuration;
using Microsoft.Win32;

namespace CogExplorer;

/// <summary>
/// CogExplorer's main window: a list on the left (blocks, transactions, resources, accounts or the wallet's own items),
/// the open item in the middle, the wallet and the API tester on the right. Without an open wallet key the window only
/// looks; with one, the ACT tiles and the item's buttons send signed transactions and the API tester signs its calls.
/// </summary>
public partial class MainWindow : Window
{
    #region Fields and construction

    /// <summary>Title used for dialogs.</summary>
    private const String Caption = "COG";
    private MainViewModel? _vm;

    /// <summary>Creates the window and its F5 and Ctrl+F bindings.</summary>
    public MainWindow()
    {
        InitializeComponent();
        InputBindings.Add(new KeyBinding(new RelayCommand(() => Refresh_Click(this, new RoutedEventArgs())), Key.F5, ModifierKeys.None));
        InputBindings.Add(new KeyBinding(new RelayCommand(() => { SearchBox.Focus(); SearchBox.SelectAll(); }), Key.F, ModifierKeys.Control));
    }

    /// <summary>The view model; throws while the window is still starting.</summary>
    private MainViewModel Vm => _vm ?? throw new InvalidOperationException("CogExplorer is still starting.");

    /// <summary>The session.</summary>
    private CogExplorerSession Session => Vm.Session;

    #endregion

    #region Start-up and closing

    /// <summary>Settings are read once: appsettings.json, then environment variables. Then the newest blocks are shown.</summary>
    private async void Window_Loaded(Object sender, RoutedEventArgs e)
    {
        IsEnabled = false;
        Cursor = Cursors.Wait;
        try
        {
            IConfigurationRoot configuration = await Task.Run(() => CogExplorerConfiguration.Load());
            CogExplorerOptions options = CogExplorerOptions.From(configuration);
            _vm = new MainViewModel(new CogExplorerSession(options), CogExplorerConfiguration.Describe(configuration));
            DataContext = _vm;
        }
        catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException or FormatException or UriFormatException or HttpRequestException)
        {
            HelmDialog.Show(this, ex.Message, "Settings", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
            return;
        }
        finally
        {
            Cursor = null;
            IsEnabled = true;
        }
        await Busy(async () =>
        {
            await LoadStatusAsync();
            await LoadBlocksAsync();
        }, quiet: true);
    }

    /// <summary>Closes the key and the client.</summary>
    private void Window_Closing(Object? sender, CancelEventArgs e)
    {
        _vm?.Session.Dispose();
    }

    #endregion

    #region Exploring

    /// <summary>Reads the chain status for the CHAIN box.</summary>
    private async Task LoadStatusAsync()
    {
        Vm.ShowStatus(await Session.StatusAsync());
    }

    /// <summary>Lists the newest blocks.</summary>
    private async Task LoadBlocksAsync()
    {
        List<ExplorerRow> rows = await Session.BlockRowsAsync();
        Vm.ShowList(MainViewModel.BlocksMode, "BLOCKS", rows, "Newest first. Double-click a block to see its transactions.");
        Vm.Status = $"{rows.Count} newest block(s).";
    }

    /// <summary>Lists pending, then confirmed transactions.</summary>
    private async Task LoadTransactionsAsync()
    {
        List<ExplorerRow> rows = await Session.PendingRowsAsync();
        Int32 pending = rows.Count;
        rows.AddRange(await Session.TransactionRowsAsync());
        Vm.ShowList(MainViewModel.TransactionsMode, "TRANSACTIONS", rows, "Waiting for a block first, then the newest confirmed. Double-click to open.");
        Vm.Status = $"{pending} waiting, {rows.Count - pending} newest confirmed transaction(s).";
    }

    /// <summary>Lists resources (filtered by the words typed).</summary>
    private async Task LoadResourcesAsync()
    {
        String filter = Vm.ResourceFilter.Trim();
        List<ExplorerRow> rows = await Session.ResourceRowsAsync(new CogResourceQuery { Text = filter.Length > 0 ? filter : null });
        Vm.ShowList(MainViewModel.ResourcesMode, "RESOURCES", rows,
            Session.HasWallet ? "Public resources and the private ones your key may read." : "Public resources. Open a wallet key to also see private ones you may read.");
        Vm.Status = $"{rows.Count} resource(s)" + (filter.Length > 0 ? $" matching \"{filter}\"." : ".");
    }

    /// <summary>Lists accounts.</summary>
    private async Task LoadAccountsAsync()
    {
        List<ExplorerRow> rows = await Session.AccountRowsAsync();
        Vm.ShowList(MainViewModel.AccountsMode, "ACCOUNTS", rows, "Every key registered on the chain. Double-click to open.");
        Vm.Status = $"{rows.Count} account(s).";
    }

    /// <summary>Lists the open key's resources, grants and leases.</summary>
    private async Task LoadWalletItemsAsync()
    {
        List<ExplorerRow> rows = await Session.WalletRowsAsync();
        Vm.ShowWallet();
        Vm.ShowList(MainViewModel.WalletMode, "MY ITEMS", rows, "Resources the key owns, then grants and leases it holds.");
        Vm.Status = Session.Account == null ? "The key is not registered on this chain yet." : $"{rows.Count} item(s) of {Session.Account.Name}.";
    }

    /// <summary>Shows blocks.</summary>
    private async void Blocks_Click(Object sender, RoutedEventArgs e) => await Busy(LoadBlocksAsync);

    /// <summary>Shows transactions.</summary>
    private async void Transactions_Click(Object sender, RoutedEventArgs e) => await Busy(LoadTransactionsAsync);

    /// <summary>Shows resources.</summary>
    private async void Resources_Click(Object sender, RoutedEventArgs e) => await Busy(LoadResourcesAsync);

    /// <summary>Shows accounts.</summary>
    private async void Accounts_Click(Object sender, RoutedEventArgs e) => await Busy(LoadAccountsAsync);

    /// <summary>Shows the wallet's own items.</summary>
    private async void MyItems_Click(Object sender, RoutedEventArgs e) => await Busy(LoadWalletItemsAsync);

    /// <summary>Enter in the resource filter shows the resources.</summary>
    private async void ResourceFilter_KeyDown(Object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await Busy(LoadResourcesAsync);
        }
    }

    /// <summary>Asks the node to verify the whole chain.</summary>
    private async void Verify_Click(Object sender, RoutedEventArgs e)
    {
        await Busy(async () =>
        {
            CogChainVerification verification = await Session.Client.VerifyChainAsync();
            String text = verification.Valid
                ? $"The chain is valid: {verification.Blocks} block(s) and {verification.Transactions} transaction(s) checked (hashes, validator signatures, transaction signatures and rules)."
                : $"The chain is NOT valid at block #{verification.FailedBlock}: {verification.Error}";
            Vm.Status = text;
            HelmDialog.Show(this, text, "Verify chain", MessageBoxButton.OK, verification.Valid ? MessageBoxImage.Information : MessageBoxImage.Error);
        });
    }

    /// <summary>Reads the status, the list and the open item again.</summary>
    private async void Refresh_Click(Object sender, RoutedEventArgs e)
    {
        if (_vm == null)
        {
            return;
        }
        await Busy(async () =>
        {
            await LoadStatusAsync();
            await (Vm.ListMode switch
            {
                MainViewModel.TransactionsMode => LoadTransactionsAsync(),
                MainViewModel.ResourcesMode => LoadResourcesAsync(),
                MainViewModel.AccountsMode => LoadAccountsAsync(),
                MainViewModel.WalletMode when Session.HasWallet => LoadWalletItemsAsync(),
                _ => LoadBlocksAsync()
            });
            if (Vm.Detail is ExplorerDetail detail && await Session.OpenAsync(detail.Kind, detail.Id) is ExplorerDetail again)
            {
                Vm.ShowDetail(again);
            }
        });
    }

    /// <summary>Finds what the search box names.</summary>
    private async void Search_Click(Object sender, RoutedEventArgs e)
    {
        if (_vm == null || Vm.SearchText.Trim().Length == 0)
        {
            return;
        }
        await Busy(async () =>
        {
            ExplorerDetail? detail = await Session.SearchAsync(Vm.SearchText);
            if (detail == null)
            {
                Vm.Status = $"Nothing on the chain matches \"{Vm.SearchText.Trim()}\" (or you may not see it).";
                return;
            }
            Vm.ShowDetail(detail);
            Vm.Status = "Found " + detail.Kind + " " + detail.Id + ".";
        });
    }

    /// <summary>Enter in the search box searches.</summary>
    private void SearchBox_KeyDown(Object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            Search_Click(sender, e);
        }
    }

    /// <summary>Double-click opens the row.</summary>
    private async void ListGrid_MouseDoubleClick(Object sender, MouseButtonEventArgs e)
    {
        if (ListGrid.SelectedItem is ExplorerRow row)
        {
            await OpenAsync(row.Kind, row.Id);
        }
    }

    /// <summary>Enter opens the row.</summary>
    private async void ListGrid_PreviewKeyDown(Object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && ListGrid.SelectedItem is ExplorerRow row)
        {
            e.Handled = true;
            await OpenAsync(row.Kind, row.Id);
        }
    }

    /// <summary>A link in the open item opens what it points to.</summary>
    private async void Link_Click(Object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is ExplorerLink link)
        {
            await OpenAsync(link.Kind, link.Id);
        }
    }

    /// <summary>Opens an item in the middle.</summary>
    private Task OpenAsync(String kind, String id) => Busy(async () =>
    {
        ExplorerDetail? detail = await Session.OpenAsync(kind, id);
        if (detail == null)
        {
            Vm.Status = $"COG has no {kind} {id}" + (Session.HasWallet ? " (or your key may not see it)." : " (or it is private: open a wallet key).");
            return;
        }
        Vm.ShowDetail(detail);
        Vm.Status = detail.Caption.Length > 0 ? detail.Caption.ToLowerInvariant() + ": " + detail.Title : detail.Title;
    });

    #endregion

    #region Wallet

    /// <summary>Opens a key from the wallet folder.</summary>
    private async void OpenWallet_Click(Object sender, RoutedEventArgs e)
    {
        if (_vm == null)
        {
            return;
        }
        List<WalletEntry> entries;
        try
        {
            entries = Session.Wallet.List();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            HelmDialog.Show(this, ex.Message, Caption, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        if (entries.Count == 0)
        {
            HelmDialog.Show(this, "Your wallet has no keys yet (" + Session.Wallet.Folder + "). Use NEW KEY to make one, or IMPORT a key file.", "Open wallet", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        WalletEntry? entry = Prompt.Choose(this, "Open wallet", "The key to sign with. Keys are kept in " + Session.Wallet.Folder + ".", entries, "Open");
        if (entry == null)
        {
            return;
        }
        String? password = null;
        if (entry.Protected)
        {
            password = Prompt.AskPassword(this, "Open " + entry.Name, "The key is protected: type its password.", okText: "Open");
            if (password == null)
            {
                return;
            }
        }
        await OpenKeyAsync(entry, password);
    }

    /// <summary>Opens a key and shows what it has.</summary>
    private Task OpenKeyAsync(WalletEntry entry, String? password) => Busy(async () =>
    {
        await Session.OpenWalletAsync(entry, password);
        Vm.ShowWallet();
        Vm.Status = Session.Account == null
            ? $"Key {entry.Name} is open but not registered on this chain: REGISTER it, or give {entry.Address} to a validator or admin."
            : $"Signing as {Session.Account.Name} ({entry.Address}).";
        if (Session.Account != null)
        {
            await LoadWalletItemsAsync();
        }
    });

    /// <summary>Creates a key in the wallet and opens it.</summary>
    private async void NewKey_Click(Object sender, RoutedEventArgs e)
    {
        if (_vm == null)
        {
            return;
        }
        String? name = Prompt.Ask(this, "New key", "A name for the key (for example your name, or the server or software it is for).", "", "Next");
        if (name == null)
        {
            return;
        }
        String? password = Prompt.AskPassword(this, "New key", "A password to protect the key on this computer (recommended). Leave it empty for none.", allowEmpty: true, confirm: true, okText: "Create");
        if (password == null)
        {
            return;
        }
        WalletEntry entry;
        try
        {
            entry = Session.Wallet.Create(name, password);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or CryptographicException)
        {
            HelmDialog.Show(this, ex.Message, "New key", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        await OpenKeyAsync(entry, password.Length == 0 ? null : password);
    }

    /// <summary>Imports a key file into the wallet.</summary>
    private void Import_Click(Object sender, RoutedEventArgs e)
    {
        if (_vm == null)
        {
            return;
        }
        OpenFileDialog dialog = new OpenFileDialog { Title = "Import a COG key", Filter = "COG key files (*.cogkey;*.json)|*.cogkey;*.json|All files (*.*)|*.*" };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }
        try
        {
            CogKeyFile file = CogKeyPair.ReadKeyFile(dialog.FileName);
            String? filePassword = null;
            if (!String.IsNullOrWhiteSpace(file.EncryptedPrivateKey))
            {
                filePassword = Prompt.AskPassword(this, "Import key", "The key file is protected: type its password. It stays protected with the same password.", okText: "Import");
                if (filePassword == null)
                {
                    return;
                }
            }
            WalletEntry entry = Session.Wallet.ImportFile(dialog.FileName, filePassword);
            Vm.Status = $"Imported {entry.Name} ({entry.Address}). OPEN it to sign with it.";
            HelmDialog.Show(this, Vm.Status, "Import key", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or InvalidDataException or CryptographicException or ArgumentException or FormatException)
        {
            HelmDialog.Show(this, ex.Message, "Import key", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>Copies the open key's file out of the wallet (a backup or for another computer).</summary>
    private void Export_Click(Object sender, RoutedEventArgs e)
    {
        if (_vm == null || Session.WalletEntry is not WalletEntry entry)
        {
            return;
        }
        SaveFileDialog dialog = new SaveFileDialog
        {
            Title = "Export " + entry.Name, FileName = Path.GetFileName(entry.Path), Filter = "COG key files (*.cogkey)|*.cogkey"
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }
        try
        {
            Session.Wallet.Export(entry, dialog.FileName, overwrite: true);
            Vm.Status = "Exported " + entry.Name + " to " + dialog.FileName + (entry.Protected ? " (still password-protected)." : ". Keep it safe: it holds the private key unprotected.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            HelmDialog.Show(this, ex.Message, "Export key", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>Closes the open key.</summary>
    private async void Lock_Click(Object sender, RoutedEventArgs e)
    {
        if (_vm == null)
        {
            return;
        }
        Session.CloseWallet();
        Vm.ShowWallet();
        Vm.Status = "Wallet locked: looking only.";
        if (Vm.ListMode == MainViewModel.WalletMode)
        {
            await Busy(LoadBlocksAsync);
        }
    }

    /// <summary>Copies the open key's address.</summary>
    private void CopyAddress_Click(Object sender, RoutedEventArgs e)
    {
        if (_vm != null && Vm.WalletAddress.Length > 0)
        {
            Clipboard.SetText(Vm.WalletAddress);
            Vm.Status = "Address copied.";
        }
    }

    /// <summary>Opens the open key's account.</summary>
    private async void OpenAccount_Click(Object sender, RoutedEventArgs e)
    {
        if (_vm != null && Vm.WalletAddress.Length > 0)
        {
            await OpenAsync("account", Vm.WalletAddress);
        }
    }

    #endregion

    #region Wallet actions

    /// <summary>An ACT tile or button: its CommandParameter names the action.</summary>
    private async void Action_Click(Object sender, RoutedEventArgs e)
    {
        if (sender is Button { CommandParameter: String key })
        {
            await RunActionAsync(key, null);
        }
    }

    /// <summary>MORE: the other actions in a menu.</summary>
    private void More_Click(Object sender, RoutedEventArgs e)
    {
        ContextMenu menu = new ContextMenu { PlacementTarget = MoreButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (WalletAction action in WalletActions.All.Where(action => action.Key is not ("resource" or "grant" or "lease")))
        {
            MenuItem item = new MenuItem { Header = action.Title, ToolTip = action.Description };
            String key = action.Key;
            item.Click += async (_, _) => await RunActionAsync(key, null);
            menu.Items.Add(item);
        }
        menu.IsOpen = true;
    }

    /// <summary>A button under the open item: the action with the item's id filled in.</summary>
    private async void DetailAction_Click(Object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is DetailAction detailAction)
        {
            await RunActionAsync(detailAction.ActionKey, Vm.DetailContext());
        }
    }

    /// <summary>Shows the action's form, signs and sends the transaction, waits for its block and opens what it changed.</summary>
    private async Task RunActionAsync(String key, IReadOnlyDictionary<String, String>? context)
    {
        if (_vm == null || !Session.HasWallet)
        {
            HelmDialog.Show(this, "Open a wallet key first: transactions are signed with it.", Caption, MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        WalletAction action = WalletActions.Find(key);
        ActionWindow window = new ActionWindow(this, action, action.Defaults(context), Vm.WalletText);
        if (window.ShowDialog() != true)
        {
            return;
        }
        Dictionary<String, String> values = window.Values;
        await Busy(async () =>
        {
            Vm.Status = action.Title + ": signing, sending and waiting for a block…";
            WalletActionResult result = await action.ExecuteAsync(Session, values);
            Vm.ShowWallet();
            await LoadStatusAsync();
            if (result.OpenKind.Length > 0 && await Session.OpenAsync(result.OpenKind, result.OpenId) is ExplorerDetail detail)
            {
                Vm.ShowDetail(detail);
            }
            if (Vm.ListMode == MainViewModel.WalletMode)
            {
                await LoadWalletItemsAsync();
            }
            Vm.Status = result.Message + (result.TransactionId.Length > 0 ? " · tx " + ExplorerFormat.Short(result.TransactionId, 16) : "");
        });
    }

    #endregion

    #region API tester

    /// <summary>Puts the open resource in the tester and sends a GET to its root.</summary>
    private void TestThisApi_Click(Object sender, RoutedEventArgs e)
    {
        if (_vm != null && Vm.Detail is { Kind: "resource" } detail)
        {
            Vm.ApiTarget = "resource";
            Vm.ApiResourceId = detail.Id;
            SendApi_Click(sender, e);
        }
    }

    /// <summary>Sends the tester's request.</summary>
    private async void SendApi_Click(Object sender, RoutedEventArgs e)
    {
        if (_vm == null)
        {
            return;
        }
        ApiTestRequest request = Vm.ApiRequest();
        request.Sign = request.Sign && Session.HasWallet;
        await Busy(async () =>
        {
            ApiTestResult result = await new ApiTester(Session).SendAsync(request);
            Vm.ShowApiResult(result);
            Vm.Status = (result.StatusCode is 401 or 403 && !Session.HasWallet)
                ? result.Status + ": the API wants a signed request from a key with a grant. Open a wallet key."
                : result.Summary;
        });
    }

    #endregion

    #region Busy

    /// <summary>Runs work with the window disabled; failures are shown in the status strip and, unless quiet, a dialog.</summary>
    private async Task Busy(Func<Task> work, Boolean quiet = false)
    {
        IsEnabled = false;
        Cursor = Cursors.Wait;
        try
        {
            await work();
        }
        catch (Exception ex) when (ex is CogApiException or HttpRequestException or InvalidOperationException or ArgumentException or FormatException
            or TimeoutException or TaskCanceledException or CryptographicException or IOException or InvalidDataException or UnauthorizedAccessException or KeyNotFoundException)
        {
            String message = ex is CryptographicException ? ex.Message
                : ex is HttpRequestException ? "Cannot reach the COG node at " + (_vm?.CogApiUrl ?? "") + ": " + ex.Message
                : ex.Message;
            if (_vm != null)
            {
                Vm.Status = message;
            }
            if (!quiet)
            {
                HelmDialog.Show(this, message, Caption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        finally
        {
            Cursor = null;
            IsEnabled = true;
        }
    }

    #endregion
}
