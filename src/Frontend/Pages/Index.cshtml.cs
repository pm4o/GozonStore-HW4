using Frontend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Frontend.Pages;

[IgnoreAntiforgeryToken] 
public sealed class IndexModel : PageModel
{
    private readonly GatewayClient _client;

    public IndexModel(GatewayClient client)
    {
        _client = client;
    }

    [BindProperty(SupportsGet = true)]
    public long UserId { get; set; } = 1;

    [BindProperty]
    public long TopUpAmount { get; set; } = 1000;

    [BindProperty]
    public long OrderAmount { get; set; } = 250;

    [BindProperty]
    public string OrderDescription { get; set; } = "Test order";

    public string BalanceText { get; private set; } = "-";
    public string OrdersRaw { get; private set; } = "[]";

    public string PaymentsStatus { get; private set; } = "";
    public bool PaymentsStatusOk { get; private set; } = true;

    public string OrdersStatus { get; private set; } = "";
    public bool OrdersStatusOk { get; private set; } = true;

    public async Task OnGet(CancellationToken cancellationToken)
    {
        await Load(cancellationToken);
    }

    public async Task<IActionResult> OnPostCreateAccount(long userId, CancellationToken cancellationToken)
    {
        UserId = userId;
        var ok = await _client.CreateAccount(userId, cancellationToken);
        PaymentsStatusOk = ok;
        PaymentsStatus = ok ? "Account created" : "Account create failed";
        await Load(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostTopUp(long userId, long topUpAmount, CancellationToken cancellationToken)
    {
        UserId = userId;
        TopUpAmount = topUpAmount;
        var ok = await _client.TopUp(userId, topUpAmount, cancellationToken);
        PaymentsStatusOk = ok;
        PaymentsStatus = ok ? "TopUp ok" : "TopUp failed";
        await Load(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateOrder(long userId, long orderAmount, string orderDescription, CancellationToken cancellationToken)
    {
        UserId = userId;
        OrderAmount = orderAmount;
        OrderDescription = orderDescription;
        var id = await _client.CreateOrder(userId, orderAmount, orderDescription, cancellationToken);
        OrdersStatusOk = id is not null;
        OrdersStatus = id is not null ? $"Order created: {id}" : "Order create failed";
        await Load(cancellationToken);
        return Page();
    }

    private async Task Load(CancellationToken cancellationToken)
    {
        var balance = await _client.GetBalance(UserId, cancellationToken);
        BalanceText = balance is null ? "n/a" : balance.Value.ToString();
        OrdersRaw = await _client.ListOrdersRaw(UserId, cancellationToken);
    }
}
