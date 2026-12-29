// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CogExplorerCore;
using CogSdk.Models;

namespace CogExplorer;

/// <summary>
/// State of CogExplorer's main window: the chain summary, the list on the left (blocks, transactions, resources,
/// accounts or the wallet's own items), the open item in the middle, and the wallet and API tester on the right.
/// Everything that signs is enabled only while a wallet key is open.
/// </summary>
public sealed class MainViewModel : Notifier
{
    #region Fields and construction

    /// <summary>The list shows blocks.</summary>
    public const String BlocksMode = "blocks";
    /// <summary>The list shows transactions.</summary>
    public const String TransactionsMode = "transactions";
    /// <summary>The list shows resources.</summary>
    public const String ResourcesMode = "resources";
    /// <summary>The list shows accounts.</summary>
    public const String AccountsMode = "accounts";
    /// <summary>The list shows the open wallet key's resources, grants and leases.</summary>
    public const String WalletMode = "wallet";

    private String _status = "", _listMode = BlocksMode, _listTitle = "BLOCKS", _listHint = "", _chainText = "…", _chainDetail = "", _searchText = "", _resourceFilter = "";
    private ExplorerDetail? _detail;
    private String _walletAddress = "", _walletAccountText = "", _apiTarget = "resource", _apiResourceId = "", _apiMethod = "GET", _apiPath = "/", _apiBody = "", _apiHeaders = "";
    private Boolean _apiSign = true, _walletRegistered;
    private String _apiSummary = "", _apiResponseHeaders = "", _apiResponseBody = "", _apiUrl = "";

    /// <summary>Creates the view model for a session; settingsDescription is shown in the status bar.</summary>
    public MainViewModel(CogExplorerSession session, String settingsDescription)
    {
        Session = session;
        Settings = settingsDescription;
        Session.PropertyChanged += Session_PropertyChanged;
        Status = "Looking only. Open a wallet key to send transactions and call APIs with your grants.";
    }

    /// <summary>The session (COG client and open wallet key).</summary>
    public CogExplorerSession Session { get; }

    /// <summary>Address of the COG node.</summary>
    public String CogApiUrl => Session.Options.CogApiUrl;

    /// <summary>Settings description shown in the status bar.</summary>
    public String Settings { get; }

    /// <summary>Status bar text.</summary>
    public String Status { get => _status; set => Set(ref _status, value); }

    /// <summary>Passes the session's wallet changes on to the bindings.</summary>
    private void Session_PropertyChanged(Object? sender, PropertyChangedEventArgs e)
    {
        Changed(nameof(HasWallet));
        Changed(nameof(WalletText));
        Changed(nameof(CanTestApi));
    }

    #endregion

    #region Chain summary and search

    /// <summary>One line on the chain: height, validators, pending.</summary>
    public String ChainText { get => _chainText; private set => Set(ref _chainText, value); }

    /// <summary>The tooltip of the chain box.</summary>
    public String ChainDetail { get => _chainDetail; private set => Set(ref _chainDetail, value); }

    /// <summary>What is typed in the search box.</summary>
    public String SearchText { get => _searchText; set => Set(ref _searchText, value); }

    /// <summary>Shows the chain's status.</summary>
    public void ShowStatus(CogChainStatus status)
    {
        ChainText = String.Format(CultureInfo.InvariantCulture, "#{0} · {1} tx", status.Height, status.Transactions);
        ChainDetail = $"Chain {status.ChainId}\nHeight {status.Height}, last block {status.LastBlockUtc:u}\n" +
            $"{status.Accounts} accounts, {status.Resources} resources, {status.ActiveGrants} active grants, {status.ActiveLeases} active leases\n" +
            $"{status.Pending} transaction(s) waiting for a block\n" +
            $"{status.Validators.Count} validator(s): {String.Join(", ", status.Validators.Select(validator => validator.Name.Length > 0 ? validator.Name : ExplorerFormat.Short(validator.Address, 16)))}\n" +
            (status.OpenRegistration ? "Anyone may register an account." : "Accounts are registered by validators and admins.");
    }

    #endregion

    #region List

    /// <summary>What the list shows (one of the *Mode constants).</summary>
    public String ListMode { get => _listMode; private set { if (Set(ref _listMode, value)) { Changed(nameof(IsResourcesMode)); } } }

    /// <summary>True while the list shows resources (the filter box is shown).</summary>
    public Boolean IsResourcesMode => ListMode == ResourcesMode;

    /// <summary>The list's header.</summary>
    public String ListTitle { get => _listTitle; private set => Set(ref _listTitle, value); }

    /// <summary>The line under the list.</summary>
    public String ListHint { get => _listHint; private set => Set(ref _listHint, value); }

    /// <summary>Words the resource list is filtered by (id, name, description, tags).</summary>
    public String ResourceFilter { get => _resourceFilter; set => Set(ref _resourceFilter, value); }

    /// <summary>The rows of the list.</summary>
    public ObservableCollection<ExplorerRow> Rows { get; } = new ObservableCollection<ExplorerRow>();

    /// <summary>Shows rows in the list.</summary>
    public void ShowList(String mode, String title, IEnumerable<ExplorerRow> rows, String hint)
    {
        ListMode = mode;
        ListTitle = title;
        Rows.Clear();
        foreach (ExplorerRow row in rows)
        {
            Rows.Add(row);
        }
        ListHint = Rows.Count == 0 ? "Nothing here yet." : hint;
    }

    #endregion

    #region Open item

    /// <summary>The open item, or null.</summary>
    public ExplorerDetail? Detail
    {
        get => _detail;
        private set
        {
            if (Set(ref _detail, value))
            {
                Changed(nameof(HasDetail));
                Changed(nameof(CanTestApi));
                Changed(nameof(DetailActions));
                Changed(nameof(HasDetailActions));
            }
        }
    }

    /// <summary>Whether an item is open.</summary>
    public Boolean HasDetail => Detail != null;

    /// <summary>Opens an item; a resource with an HTTP endpoint is put in the API tester.</summary>
    public void ShowDetail(ExplorerDetail detail)
    {
        Detail = detail;
        if (detail.Kind == "resource" && detail.CanTestApi)
        {
            ApiTarget = "resource";
            ApiResourceId = detail.Id;
        }
    }

    /// <summary>Whether the open item is a resource whose API can be tried.</summary>
    public Boolean CanTestApi => Detail?.CanTestApi == true;

    /// <summary>Wallet actions that fit the open item (shown as buttons under it).</summary>
    public IReadOnlyList<DetailAction> DetailActions => Detail?.Kind switch
    {
        "resource" => new[] { new DetailAction("Grant access…", "grant"), new DetailAction("Lease…", "lease"), new DetailAction("Report usage…", "usage"), new DetailAction("Heartbeat…", "heartbeat"), new DetailAction("Retire…", "retire") },
        "grant" => new[] { new DetailAction("Revoke…", "revoke") },
        "lease" => new[] { new DetailAction("Release…", "release"), new DetailAction("Report usage…", "usage") },
        "account" => new[] { new DetailAction("Grant this account access…", "grant") },
        _ => Array.Empty<DetailAction>()
    };

    /// <summary>Whether there are actions for the open item.</summary>
    public Boolean HasDetailActions => DetailActions.Count > 0;

    /// <summary>Values the open item fills into an action's form.</summary>
    public Dictionary<String, String> DetailContext()
    {
        Dictionary<String, String> context = new Dictionary<String, String>(StringComparer.Ordinal);
        switch (Detail?.Kind)
        {
            case "resource":
                context["resourceId"] = Detail.Id;
                break;
            case "grant":
                context["grantId"] = Detail.Id;
                break;
            case "lease":
                context["leaseId"] = Detail.Id;
                String? resource = Detail.Links.FirstOrDefault(link => link.Kind == "resource")?.Id;
                if (resource != null)
                {
                    context["resourceId"] = resource;
                }
                break;
            case "account":
                context["grantee"] = Detail.Id;
                break;
        }
        return context;
    }

    #endregion

    #region Wallet

    /// <summary>Whether a wallet key is open.</summary>
    public Boolean HasWallet => Session.HasWallet;

    /// <summary>The open key, for the command deck.</summary>
    public String WalletText => Session.WalletText;

    /// <summary>The open key's address.</summary>
    public String WalletAddress { get => _walletAddress; private set => Set(ref _walletAddress, value); }

    /// <summary>What the open key's account is (or that it is not registered).</summary>
    public String WalletAccountText { get => _walletAccountText; private set => Set(ref _walletAccountText, value); }

    /// <summary>Whether the open key has an account on the chain.</summary>
    public Boolean WalletRegistered { get => _walletRegistered; private set => Set(ref _walletRegistered, value); }

    /// <summary>Shows the open key's address and account (call after opening, closing or registering).</summary>
    public void ShowWallet()
    {
        WalletAddress = Session.Key?.Address ?? String.Empty;
        CogAccount? account = Session.Account;
        WalletRegistered = account != null;
        WalletAccountText = Session.Key == null ? String.Empty
            : account == null ? "Not registered on this chain yet: REGISTER records it (when registration is open), or give the address to a validator or admin."
            : $"{account.Name} · {account.Kind}{(account.Validator ? " · validator" : account.Admin ? " · admin" : "")}{(account.Disabled ? " · DISABLED" : "")} · {account.Nonce} transaction(s) sent";
        Changed(nameof(HasWallet));
        Changed(nameof(WalletText));
    }

    #endregion

    #region API tester

    /// <summary>Where the API tester sends: resource, node or url.</summary>
    public String ApiTarget { get => _apiTarget; set { if (Set(ref _apiTarget, value)) { Changed(nameof(IsResourceTarget)); } } }

    /// <summary>The API tester's targets.</summary>
    public IReadOnlyList<String> ApiTargets { get; } = new[] { "resource", "node", "url" };

    /// <summary>Whether the target is a resource (the resource id box is shown).</summary>
    public Boolean IsResourceTarget => ApiTarget == "resource";

    /// <summary>The resource whose API is called.</summary>
    public String ApiResourceId { get => _apiResourceId; set => Set(ref _apiResourceId, value); }

    /// <summary>The HTTP method.</summary>
    public String ApiMethod { get => _apiMethod; set => Set(ref _apiMethod, value); }

    /// <summary>The HTTP methods offered.</summary>
    public IReadOnlyList<String> ApiMethods { get; } = new[] { "GET", "POST", "PUT", "PATCH", "DELETE", "HEAD" };

    /// <summary>The path (or full URL).</summary>
    public String ApiPath { get => _apiPath; set => Set(ref _apiPath, value); }

    /// <summary>The JSON body.</summary>
    public String ApiBody { get => _apiBody; set => Set(ref _apiBody, value); }

    /// <summary>Extra headers.</summary>
    public String ApiHeaders { get => _apiHeaders; set => Set(ref _apiHeaders, value); }

    /// <summary>Whether to sign with the open wallet key.</summary>
    public Boolean ApiSign { get => _apiSign; set => Set(ref _apiSign, value); }

    /// <summary>The URL last called.</summary>
    public String ApiUrl { get => _apiUrl; private set => Set(ref _apiUrl, value); }

    /// <summary>Status, time and signer of the last call.</summary>
    public String ApiSummary { get => _apiSummary; private set => Set(ref _apiSummary, value); }

    /// <summary>The last response's headers.</summary>
    public String ApiResponseHeaders { get => _apiResponseHeaders; private set => Set(ref _apiResponseHeaders, value); }

    /// <summary>The last response's body.</summary>
    public String ApiResponseBody { get => _apiResponseBody; private set => Set(ref _apiResponseBody, value); }

    /// <summary>The request typed in the tester.</summary>
    public ApiTestRequest ApiRequest() => new ApiTestRequest
    {
        Target = ApiTarget, ResourceId = ApiResourceId, Method = ApiMethod, Path = ApiPath, Body = ApiBody, Headers = ApiHeaders, Sign = ApiSign
    };

    /// <summary>Shows a call's result.</summary>
    public void ShowApiResult(ApiTestResult result)
    {
        ApiUrl = result.Url;
        ApiSummary = result.Summary;
        ApiResponseHeaders = result.Headers;
        ApiResponseBody = result.Body;
    }

    #endregion
}
