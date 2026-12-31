using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.Application.Services;
using Salon.Contracts;

namespace Salon.Api.Controllers;

// Everyone who is logged in can read these lists. Only the admin can change
// stylists, services and products; staff can add and edit clients.

[ApiController]
[Route("api/stylists")]
public class StylistsController(CatalogService catalog) : ControllerBase
{
    [HttpGet]
    public Task<List<StylistDto>> List(CancellationToken ct) => catalog.ListStylistsAsync(ct);

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public Task<StylistDto> Create(StylistDto dto, CancellationToken ct) => catalog.CreateStylistAsync(dto, ct);

    [HttpPut("{id:int}"), Authorize(Roles = Roles.Admin)]
    public Task<StylistDto> Update(int id, StylistDto dto, CancellationToken ct) => catalog.UpdateStylistAsync(id, dto, ct);
}

[ApiController]
[Route("api/services")]
public class ServicesController(CatalogService catalog) : ControllerBase
{
    [HttpGet]
    public Task<List<ServiceDto>> List(CancellationToken ct) => catalog.ListServicesAsync(ct);

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public Task<ServiceDto> Create(ServiceDto dto, CancellationToken ct) => catalog.CreateServiceAsync(dto, ct);

    [HttpPut("{id:int}"), Authorize(Roles = Roles.Admin)]
    public Task<ServiceDto> Update(int id, ServiceDto dto, CancellationToken ct) => catalog.UpdateServiceAsync(id, dto, ct);
}

[ApiController]
[Route("api/products")]
public class ProductsController(CatalogService catalog) : ControllerBase
{
    [HttpGet]
    public Task<List<ProductDto>> List(CancellationToken ct) => catalog.ListProductsAsync(ct);

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public Task<ProductDto> Create(ProductDto dto, CancellationToken ct) => catalog.CreateProductAsync(dto, ct);

    [HttpPut("{id:int}"), Authorize(Roles = Roles.Admin)]
    public Task<ProductDto> Update(int id, ProductDto dto, CancellationToken ct) => catalog.UpdateProductAsync(id, dto, ct);
}

[ApiController]
[Route("api/clients")]
public class ClientsController(CatalogService catalog) : ControllerBase
{
    [HttpGet]
    public Task<List<ClientDto>> List(CancellationToken ct) => catalog.ListClientsAsync(ct);

    [HttpPost]
    public Task<ClientDto> Create(ClientDto dto, CancellationToken ct) => catalog.CreateClientAsync(dto, ct);

    [HttpPut("{id:int}")]
    public Task<ClientDto> Update(int id, ClientDto dto, CancellationToken ct) => catalog.UpdateClientAsync(id, dto, ct);
}
