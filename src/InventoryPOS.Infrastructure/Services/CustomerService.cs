using FluentValidation;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Application.Validators;
using InventoryPOS.Domain.Entities;
using InventoryPOS.Shared.DTOs;

namespace InventoryPOS.Infrastructure.Services;

public class CustomerService : ICustomerService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateCustomerDto> _createValidator;
    private readonly IValidator<UpdateCustomerDto> _updateValidator;

    public CustomerService(
        IUnitOfWork unitOfWork,
        IValidator<CreateCustomerDto>? createValidator = null,
        IValidator<UpdateCustomerDto>? updateValidator = null)
    {
        _unitOfWork = unitOfWork;
        _createValidator = createValidator ?? new CreateCustomerDtoValidator();
        _updateValidator = updateValidator ?? new UpdateCustomerDtoValidator();
    }

    public async Task<IEnumerable<CustomerDto>> GetAllCustomersAsync(CancellationToken cancellationToken = default)
    {
        var customers = await _unitOfWork.Customers.GetAllAsync();
        return customers.Select(MapToDto).ToList();
    }

    public async Task<CustomerDto?> GetCustomerByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await _unitOfWork.Customers.GetByIdAsync(id);
        return customer == null ? null : MapToDto(customer);
    }

    public async Task<ServiceResult<CustomerDto>> CreateCustomerAsync(CreateCustomerDto dto, CancellationToken cancellationToken = default)
    {
        var validationResult = await _createValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            return ServiceResult<CustomerDto>.Failed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        try
        {
            var customer = new Customer
            {
                FullName = dto.FullName,
                Phone = dto.Phone,
                Email = dto.Email,
                Address = dto.Address,
                CreditLimit = dto.CreditLimit
            };

            await _unitOfWork.Customers.AddAsync(customer);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<CustomerDto>.Succeeded(MapToDto(customer));
        }
        catch (Exception ex)
        {
            return ServiceResult<CustomerDto>.Failed($"Error creating customer: {ex.Message}");
        }
    }

    public async Task<ServiceResult<CustomerDto>> UpdateCustomerAsync(UpdateCustomerDto dto, CancellationToken cancellationToken = default)
    {
        var validationResult = await _updateValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            return ServiceResult<CustomerDto>.Failed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        try
        {
            var customer = await _unitOfWork.Customers.GetByIdAsync(dto.Id);
            if (customer == null)
            {
                return ServiceResult<CustomerDto>.Failed($"Customer with ID {dto.Id} was not found.");
            }

            customer.FullName = dto.FullName;
            customer.Phone = dto.Phone;
            customer.Email = dto.Email;
            customer.Address = dto.Address;
            customer.CreditLimit = dto.CreditLimit;

            _unitOfWork.Customers.Update(customer);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<CustomerDto>.Succeeded(MapToDto(customer));
        }
        catch (Exception ex)
        {
            return ServiceResult<CustomerDto>.Failed($"Error updating customer: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeleteCustomerAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var customer = await _unitOfWork.Customers.GetByIdAsync(id);
            if (customer == null)
            {
                return ServiceResult.Failed($"Customer with ID {id} was not found.");
            }

            _unitOfWork.Customers.Delete(customer);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult.Succeeded();
        }
        catch (Exception ex)
        {
            return ServiceResult.Failed($"Error deleting customer: {ex.Message}");
        }
    }

    private static CustomerDto MapToDto(Customer c)
    {
        return new CustomerDto
        {
            Id = c.Id,
            FullName = c.FullName,
            Phone = c.Phone,
            Email = c.Email,
            Address = c.Address,
            LoyaltyPoints = c.LoyaltyPoints,
            CreditBalance = c.CreditBalance,
            CreditLimit = c.CreditLimit
        };
    }
}
