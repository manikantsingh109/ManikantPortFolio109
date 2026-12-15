using ManikantPortFolio.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ManikantPortFolio.Areas.Admin.Controllers;

[
    ApiController,
    Area("Admin"),
    Route("api/v1/admin"),
    Authorize(Policy = "owner"),
    ValidateOwnerRequest
]
public class ManagementController(IAdminService admin, IFileService files, IOwnerAuth owner)
    : ControllerBase
{
    [HttpGet("{resource}/{id:guid?}")]
    public Task<IResult> Read(
        string resource,
        Guid? id,
        int page = 1,
        int pageSize = 20,
        string? status = null
    ) => admin.Read(resource, id, page, pageSize, status);

    [HttpPut("{resource}/{id:guid?}")]
    public Task<IResult> Edit(string resource, Guid? id, [FromBody] JsonObject draft) =>
        admin.Write(resource, id, draft, false);

    [HttpPost("{resource}")]
    public Task<IResult> Create(string resource, [FromBody] JsonObject draft) =>
        admin.Write(resource, null, draft, true);

    [HttpPost("{resource}/{id:guid}/{operation}")]
    public Task<IResult> StatusAction(string resource, Guid id, string operation) =>
        admin.Status(resource, id, operation);

    [HttpPatch("messages/{id:guid}")]
    public Task<IResult> Status(Guid id, State input) => admin.Message(id, input.Status, false);

    [HttpDelete("messages/{id:guid}")]
    public Task<IResult> Delete(Guid id, bool confirm) => admin.Message(id, null, confirm);

    [HttpPost("assets")]
    public Task<IResult> Upload() => files.Upload(HttpContext);

    [HttpPost("assets/{id:guid}/approve")]
    public Task<IResult> Approve(Guid id) => files.Approve(id, HttpContext);

    [HttpPost("password")]
    public Task<IResult> ChangePassword(PasswordChange input) => owner.Change(input, HttpContext);
}
