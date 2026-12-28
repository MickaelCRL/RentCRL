using RentCRL.Domain;
using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.Properties;
using RentCRL.Domain.Results;
using System;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Net;

namespace RentCRL.Application.Properties
{
    public class PropertyService : IPropertyService
    {
        private readonly IGuidProvider _guidProvider;
        private readonly IPropertyRepository _propertyRepository;
        private readonly IContractRepository _contractRepository;
        
        public PropertyService(IGuidProvider guidProvider, IPropertyRepository propertyRepository, IContractRepository contractRepository)
        {
            _guidProvider = guidProvider;
            _propertyRepository = propertyRepository;
            _contractRepository = contractRepository;
        }

        public async Task<Result<Property>> CreatePropertyAsync(string name, decimal surface, string status, Address address, Guid ownerId)
        {
            var property = new Property(_guidProvider.NewGuid(), name, surface, status, address, ownerId);
            return await _propertyRepository.AddAsync(property);
        }

        public async Task<Result<Property>> UpdatePropertyAsync(Guid propertyId, string name, decimal surface, string status, Address address)
        {
            var property = await GetPropertyByIdAsync(propertyId);
            if (property != null) 
            {
                var result = await _propertyRepository.UpdatePropertyAsync(propertyId, name, surface, status, address);
                return result;
            }
            
            return property;
        }

        public async Task<Result<Property>> GetPropertyByIdAsync(Guid propertyId)
        {
            var property = await _propertyRepository.GetByIdAsync(propertyId);
            if (property == null)
                return PropertyErrors.CouldNotFoundPropertyById;

            return property;
        }

        public async Task<Result> DeletePropertyByIdAsync(Guid propertyId)
        {
            var property = await _propertyRepository.GetByIdAsync(propertyId);
            if (property == null)
                return Result.Success();

            // Contracts and the receipts built from them refer to the property: it must outlive them
            var contracts = await _contractRepository.GetContractsByPropertyIdAsync(property.Id) ?? [];
            if (contracts.Count > 0)
                return Result.Failure(PropertyErrors.PropertyHasContracts);

            await _propertyRepository.DeleteAsync(property.Id);
            return Result.Success();
        }

        public async Task<Result<List<Property>>> GetPropertiesByOwnerIdAsync(Guid ownerId)
        {
            var response = await _propertyRepository.GetPropertiesByOwnerIdAsync(ownerId);
            return response ?? [];
        }
    }
}
