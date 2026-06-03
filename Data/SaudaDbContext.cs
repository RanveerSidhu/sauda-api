using GALerp_API.Models;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.Eventing.Reader;
using System.Linq.Expressions;
using System.Security.Claims;

namespace GALerp_API.Data
{
    public class SaudaDbContext : DbContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public SaudaDbContext(DbContextOptions<SaudaDbContext> options, IHttpContextAccessor accessor)
            : base(options)
        {
            _httpContextAccessor = accessor;
        }

        // ======================
        //       DB SETS
        // ======================
        public DbSet<User> Users { get; set; }
        public DbSet<CountryMaster> CountryMaster { get; set; }
        public DbSet<StateMaster> StateMaster { get; set; }
        public DbSet<CityMaster> CityMaster { get; set; }
        public DbSet<UnitMaster> UnitMaster { get; set; }
        public DbSet<PartyTypeMaster> PartyTypeMaster { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Inward> Inward { get; set; }
        public DbSet<Outward> Outward { get; set; }
        public DbSet<InwardOutwardMap> InwardOutwardMaps { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<PartyMaster> PartyMaster { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<MenuMaster> MenuMaster { get; set; }
        public DbSet<UserPermission> UserPermission { get; set; }




        // Add more tables here...

        // ==================================================
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Inward>()
                .Property(x => x.Amount)
                .HasComputedColumnSql("[Quantity] * [Rate]", stored: true)
                .ValueGeneratedOnAddOrUpdate();

            modelBuilder.Entity<Permission>()
                .HasIndex(p => new { p.MenuId, p.ActionName })
                .IsUnique();

            modelBuilder.Entity<Permission>()
                .HasOne(p => p.Menu)
                .WithMany(m => m.Permissions)
                .HasForeignKey(p => p.MenuId);

            modelBuilder.Entity<Outward>()
                .ToTable(tb => tb.UseSqlOutputClause(false))
                .Property(x => x.Amount)
                .HasComputedColumnSql("[Quantity] * [Rate]", stored: true)
                .ValueGeneratedOnAddOrUpdate();


            modelBuilder.Entity<InwardOutwardMap>()
               .ToTable(tb => tb.UseSqlOutputClause(false));
        }


        // ==================================================
        //         GET LOGGED IN USER ID (for auditing)
        // ==================================================
        public int? GetLoggedInUserId()
        {
            var userIdClaim = _httpContextAccessor.HttpContext?
                .User?
                .FindFirst(ClaimTypes.NameIdentifier)?
                .Value;

            if (int.TryParse(userIdClaim, out int userId))
                return userId;

            return null; // ⭐ CRITICAL
        }


        // ==================================================
        //             AUTO AUDIT HANDLING
        // ==================================================
        public override int SaveChanges()
        {
            ApplyAuditInfo();
            return base.SaveChanges();
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            ApplyAuditInfo();
            return await base.SaveChangesAsync(cancellationToken);
        }

        private void ApplyAuditInfo()
        {
            int? userId = GetLoggedInUserId();
            var entries = ChangeTracker.Entries<BaseEntity>();

            foreach (var entry in entries)
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.CreatedByUserId = userId.Value;
                    entry.Entity.CreatedOn = DateTime.Now;
                    entry.Entity.IsActive = true;
                }

                if (entry.State == EntityState.Modified)
                {
                    entry.Property("CreatedByUserId").IsModified = false;
                    entry.Property("CreatedOn").IsModified = false;

                    entry.Entity.ModifiedByUserId = userId.Value;
                    entry.Entity.ModifiedOn = DateTime.Now;
                }
            }
        }

        // ==================================================
        //             UNIVERSAL SOFT DELETE
        // ==================================================
        public async Task SoftDeleteAsync<TEntity>(int id) where TEntity : BaseEntity
        {
            var entity = await Set<TEntity>().FindAsync(id);
            if (entity == null)
                throw new Exception("Record not found.");

            entity.IsActive = false;
            await SaveChangesAsync();
        }

        // ==================================================
        //             UNIVERSAL HARD DELETE
        // ==================================================
        public async Task HardDeleteAsync<TEntity>(int id) where TEntity : BaseEntity
        {
            var entity = await Set<TEntity>().FindAsync(id);
            if (entity == null)
                throw new Exception("Record not found.");

            Set<TEntity>().Remove(entity);
            await SaveChangesAsync();
        }

        // ==================================================
        //    CHECK DEPENDENCIES BEFORE HARD DELETE
        // ==================================================
        public bool HasDependencies<TEntity>(int id) where TEntity : BaseEntity
        {
            var entityType = Model.FindEntityType(typeof(TEntity));
            var referencingFKs = entityType.GetReferencingForeignKeys();

            foreach (var fk in referencingFKs)
            {
                var dependentType = fk.DeclaringEntityType;

                // Get DbSet<TDependent>
                var dbSet = (IQueryable)GetType()
                    .GetMethod("Set", Type.EmptyTypes)
                    .MakeGenericMethod(dependentType.ClrType)
                    .Invoke(this, null);

                // Build lambda: x => x.ForeignKey == id
                var param = Expression.Parameter(dependentType.ClrType, "x");
                var property = Expression.Property(param, fk.Properties[0].Name);
                var constant = Expression.Constant(id);
                var equal = Expression.Equal(property, constant);
                var lambda = Expression.Lambda(equal, param);

                // Build Any() call
                var anyMethod = typeof(Queryable)
                    .GetMethods()
                    .First(m => m.Name == "Any" && m.GetParameters().Length == 2)
                    .MakeGenericMethod(dependentType.ClrType);

                var anyCall = Expression.Call(null, anyMethod, dbSet.Expression, lambda);

                // ⭐ Correct way — directly EXECUTE bool expression
                bool hasRows = (bool)dbSet.Provider.Execute(anyCall);

                if (hasRows)
                    return true;
            }

            return false;
        }

    }
}
