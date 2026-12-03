using InventoryPOS.Shared.DTOs;

namespace InventoryPOS.Application.Interfaces;

public interface ICustomerService
{
    Task<IEnumerable<CustomerDto>> GetAllCustomersAsync(CancellationToken cancellationToken = default);
    Task<CustomerDto?> GetCustomerByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<CustomerDto>> CreateCustomerAsync(CreateCustomerDto dto, CancellationToken cancellationToken = default);
    Task<ServiceResult<CustomerDto>> UpdateCustomerAsync(UpdateCustomerDto dto, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteCustomerAsync(int id, CancellationToken cancellationToken = default);
}
