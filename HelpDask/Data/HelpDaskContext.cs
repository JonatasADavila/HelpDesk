using HelpDask.Models;
using Microsoft.EntityFrameworkCore;

namespace HelpDask.Data
{
    public class HelpDaskContext : DbContext
    {
        public HelpDaskContext(DbContextOptions<HelpDaskContext> options) 
            : base(options)
        {
        }

        public DbSet<Chamado> Chamados { get; set; }
    }
}
