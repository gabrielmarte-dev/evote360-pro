using Domain.Entities;
using Domain.Interfaces;
using Persistence.Context;
using Persistence.Repositories.Generic;

namespace Persistence.Repositories;

public class AuditLogRepository : GenericRepository<AuditLog>, IAuditLogRepository
{
    public AuditLogRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }
}
