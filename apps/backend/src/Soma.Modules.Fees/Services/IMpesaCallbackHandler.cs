using Soma.Modules.Fees.Mpesa;

namespace Soma.Modules.Fees.Services;

public interface IMpesaCallbackHandler
{
    Task HandleAsync(MpesaCallbackDto callback, CancellationToken ct = default);
}
