using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace GLMS.Web.Models
{
    public class GLMSContext : DbContext
    {
        public GLMSContext(DbContextOptions<GLMSContext> options)
            : base(options)
        {
        }

        public DbSet<Client> Clients { get; set; }
        public DbSet<Contract> Contracts { get; set; }
        public DbSet<ServiceRequest> ServiceRequests { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Client → Contract (1-to-many)
            modelBuilder.Entity<Contract>()
                .HasOne(c => c.Client)
                .WithMany(c => c.Contracts)
                .HasForeignKey(c => c.ClientId)
                .OnDelete(DeleteBehavior.Cascade);

            // Contract → ServiceRequest (1-to-many)
            modelBuilder.Entity<ServiceRequest>()
                .HasOne(sr => sr.Contract)
                .WithMany(c => c.ServiceRequests)
                .HasForeignKey(sr => sr.ContractId)
                .OnDelete(DeleteBehavior.Cascade);

            // Optional: enforce Status values (cleaner DB)
            modelBuilder.Entity<Contract>()
                .Property(c => c.Status)
                .HasDefaultValue("Draft");

            modelBuilder.Entity<ServiceRequest>()
                .Property(sr => sr.Status)
                .HasDefaultValue("Pending");
        }
    }
}