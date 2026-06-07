using Domain.Entities;
using Domain.Interfaces;
using Persistence.Context;
using Persistence.Repositories.Generic;

namespace Persistence.Repositories;

public class ElectiveOfficeRepository : GenericRepository<ElectiveOffice>, IElectiveOfficeRepository
{
    public ElectiveOfficeRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }
}
