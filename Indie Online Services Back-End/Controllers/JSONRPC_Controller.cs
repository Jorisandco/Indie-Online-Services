using Indie_Online_Services_Back_End.RequestModels;
using Indie_Online_Services_Back_End.RequestModels.UserController;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Indie_Online_Services_Back_End.Controllers
{
    [Route("rpc")]
    [ApiController]
    public class JSONRPC_Controller : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<IEnumerable<JsonRpcResponse>>> JSONRPCCall([FromRoute] IsUserLoggedInRequestModel Request)
        {

        }
    }
}
