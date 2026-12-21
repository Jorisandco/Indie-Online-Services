using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RPC;
using Indie_Online_Services_Back_End.RPC.Delegates;
using Indie_Online_Services_Back_End.RPC.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Indie_Online_Services_Back_End.Controllers
{
    [Route("rpc")]
    [ApiController]
    public class JSONRPC_Controller(RpcMethods RPC, IServiceScopeFactory scopeFactory, ILogger<JSONRPC_Controller> _logger) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<JsonRpcResponse>> JSONRPCCall(CancellationToken token, [FromBody] JsonRpcRequest Request)
        {
            if (!RPC.Methods.TryGetValue(Request.Method, out RpcHandlerDescriptor? descriptor))
            {
                return Ok(new JsonRpcResponse
                {
                    Id = Request.Id,
                    Error = new JsonRpcError(RpcErrorCodes.MethodNotFound, "Method not found.")
                });
            }

            try
            {
                await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                IRPCHandler handlerObject = (IRPCHandler)scope.ServiceProvider.GetRequiredService(descriptor.HandlerType);

                JsonRpcResponse? response = await handlerObject.Handle(Request, token);

                if (response is null)
                    return NoContent(); // or Ok() if your client expects an empty 200 for notifications

                return Ok(response);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RPC call failed for method {Method}", Request.Method);

                return Ok(new JsonRpcResponse
                {
                    Id = Request.Id,
                    Error = new JsonRpcError(RpcErrorCodes.InternalError, "Internal RPC error.")
                });
            }
        }
    }
}
