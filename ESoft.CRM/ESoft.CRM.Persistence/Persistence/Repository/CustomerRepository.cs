using ESoft.CRM.Domain.Entities;
using ESoft.CRM.Domain.Interfaces.IRepository;
using Microsoft.EntityFrameworkCore;

namespace ESoft.CRM.Infrastructure.Persistence.Repository
{
    public class CustomerRepository : WriteRepository<Customer>, ICustomerRepository
    {
        private readonly WriteDbContext _appContext;

        public CustomerRepository(WriteDbContext appContext) : base(appContext)
        {
            //_appContext = appContext;
        }

    }
}
