using AutoMapper;
using VoxSpend.Core.Dtos;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.WebApi.Mapping;

namespace VoxSpend.Core.Mapping;

/// <summary>
/// AutoMapper profile for RecurringTransactionExecution mappings
/// </summary>
public class RecurringTransactionExecutionMappingProfile : BaseMappingProfile
{
    /// <summary>
    /// Initializes the mapping configuration for RecurringTransactionExecutions
    /// </summary>
    public RecurringTransactionExecutionMappingProfile()
    {
        // Entity to DTO mappings
        CreateMap<RecurringTransactionExecution, RecurringTransactionExecutionDto>()
            .ForMember(dest => dest.RecurringTransaction, opt =>
                opt.MapFrom(src => src.RecurringTransaction))
            .ForMember(dest => dest.Transaction, opt =>
                opt.MapFrom(src => src.Transaction));

        // Lightweight mapping without navigation properties (for performance)
        CreateMap<RecurringTransactionExecution, RecurringTransactionExecutionDto>()
            .ForMember(dest => dest.RecurringTransaction, opt => opt.Ignore())
            .ForMember(dest => dest.Transaction, opt => opt.Ignore())
            .ConstructUsing((src, context) => 
            {
                var dto = new RecurringTransactionExecutionDto
                {
                    Id = src.Id,
                    RecurringTransactionId = src.RecurringTransactionId,
                    TransactionId = src.TransactionId,
                    ScheduledDate = src.ScheduledDate,
                    ExecutedDate = src.ExecutedDate,
                    Status = src.Status,
                    ExecutedAmount = src.ExecutedAmount,
                    Notes = src.Notes,
                    StatusReason = src.StatusReason,
                    ProcessedByUserId = src.ProcessedByUserId,
                    CreatedAt = src.CreatedAt,
                    UpdatedAt = src.UpdatedAt
                };
                return dto;
            });

        // Create execution from recurring transaction (for scheduling)
        CreateMap<RecurringTransaction, RecurringTransactionExecution>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.RecurringTransactionId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.TransactionId, opt => opt.Ignore())
            .ForMember(dest => dest.ScheduledDate, opt => opt.Ignore()) // Set by scheduling logic
            .ForMember(dest => dest.ExecutedDate, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => ExecutionStatus.Pending))
            .ForMember(dest => dest.ExecutedAmount, opt => opt.Ignore())
            .ForMember(dest => dest.Notes, opt => opt.Ignore())
            .ForMember(dest => dest.StatusReason, opt => opt.Ignore())
            .ForMember(dest => dest.ProcessedByUserId, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.RecurringTransaction, opt => opt.Ignore())
            .ForMember(dest => dest.Transaction, opt => opt.Ignore());
    }
}