using Domain.Entities;
using Domain.Interfaces.Generic;

namespace Domain.Interfaces;

public interface IAuditLogRepository : IGenericRepository<AuditLog>
{
    
}