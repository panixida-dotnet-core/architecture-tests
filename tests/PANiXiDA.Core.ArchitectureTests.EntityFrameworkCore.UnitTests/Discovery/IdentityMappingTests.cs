using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Aggregates;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Persistence.Core;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Persistence.Features.Customers.Write.DbModels;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Discovery;

public sealed class IdentityMappingTests
{
    private const string CustomerRoot = ".Persistence.Features.Customers.Write";
    private static readonly Type Context = typeof(AccountsWriteDbContext);
    private static readonly Type Customer = typeof(PersistenceModuleTests.Customer);
    private static readonly PersistenceModule Module = new("Shop", Context.Assembly, Context.Assembly, Context.Assembly);
    private static readonly string Root = Context.Assembly.GetName().Name + CustomerRoot;

    [Fact(DisplayName = "Only a unique Identity model with a typed mapper in the owning feature can substitute an aggregate")]
    public void Find_WithUnrelatedOrAmbiguousMappings_DoesNotGuess()
    {
        IdentityMapping.Find(Module, Customer, Root, [Context]).ShouldBe(new IdentityMapping(Context, typeof(Account)));
        IdentityMapping.Find(Module, typeof(PersistenceModuleTests.Order), Root, [Context]).ShouldBeNull();
        IdentityMapping.Find(Module, Customer, Root, [Context, typeof(OtherContext)]).ShouldBeNull();
        IdentityMapping.Find(Module, Customer, Root, [typeof(IdentityDbContext)]).ShouldBeNull();
        IdentityMapping.Find(Module, Customer, Root, [typeof(DbContext)]).ShouldBeNull();
    }

    [Fact(DisplayName = "Both Identity arguments require explicit declarations and exact membership in the same EF model")]
    public void Discover_WithIdentityModels_ValidatesUserAndRole()
    {
        var options = new EntityFrameworkOptions
        {
            CreateServices = (_, _) => new ServiceCollection().AddDbContext<AccountsWriteDbContext>(builder =>
                builder.UseNpgsql("Host=localhost;Database=architecture_tests"))
        };
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var module = Module with { ProjectDirectory = root.FullName };
            var writes = WritePersistence.Discover(module, options).ToArray();
            writes.Length.ShouldBe(2);
            foreach (var write in writes)
            {
                write.ConfigurationViolations().Single().ShouldContain("must declare");
            }

            File.WriteAllText(Path.Combine(root.FullName, "Mappings.cs"), $$"""
                namespace {{Context.Namespace}};
                class AccountsWriteDbContext
                {
                    void Configure() { model.Entity<Account>(); model.Entity<Membership>(); }
                }
                """);
            foreach (var write in writes)
            {
                write.ConfigurationViolations().ShouldBeEmpty();
            }

            options.AlternateInlineEntityName = _ => "UnmappedAlias";
            var overridden = WritePersistence.Discover(module, options).ToArray();
            overridden.ShouldAllBe(write => write.ConfigurationViolations().Count() == 2);

            var customer = writes.Single(write => write.Aggregate == Customer);
            customer.Entities.Remove(typeof(Account)).ShouldBeTrue();
            customer.Entities.Add(typeof(Decoy.Account));
            customer.ConfigurationViolations().Single().ShouldContain("must be mapped");
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact(DisplayName = "A same-named type or an unrelated Entity method cannot supply an inline declaration")]
    public void DeclaresIdentity_WithLookalikeModel_RequiresExactCompiledType()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(root.FullName, "Mapping.cs"), $$"""
                namespace {{typeof(OtherContext).Namespace}};
                class OtherContext { void Configure() => model.Entity<Account>(); }
                """);

            var mapping = new IdentityMapping(typeof(OtherContext), typeof(Account));

            InlineConfigurations.DeclaresIdentity(root.FullName, mapping).ShouldBeFalse();
        }
        finally
        {
            root.Delete(true);
        }
    }

    private abstract class OtherContext : IdentityDbContext<Account, IdentityRole<Guid>, Guid>
    {
        protected override void OnModelCreating(ModelBuilder builder)
        {
            Entity<Account>();
            builder.Entity<Decoy.Account>();
        }

        private static void Entity<T>() => throw new NotSupportedException();
    }

    private static class Decoy
    {
        internal sealed class Account;
    }
}
