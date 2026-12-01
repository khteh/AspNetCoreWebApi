using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using Web.Api.Core.Domain.Entities;
using Web.Api.Infrastructure.Data;
using Web.Api.Infrastructure.Identity;

namespace Web.Api.IntegrationTests;
public static class SeedData
{
    public static async Task CleanUpTestData(AppIdentityDbContext dbIdentityContext, AppDbContext dbContext)
    {
        AppUser appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("testuser"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("user1"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("user2"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("deleteme"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("refreshreuseuser"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("emailconfirmuser"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("changeemailuser"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("adminuser"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("emailflowuser"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("lockuser"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("emailflowusergrpc"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("lockusergrpc"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("johndoe"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        await dbIdentityContext.SaveChangesAsync();
        await dbContext.SaveChangesAsync();
    }
    public static async Task PopulateTestData(AppIdentityDbContext dbIdentityContext, AppDbContext dbContext)
    {
        AppUser appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("testuser"));
        if (appUser == null)
            await dbIdentityContext.Users.AddAsync(new AppUser
            {
                Id = "41532945-599e-4910-9599-0e7402017fbe",
                UserName = "testuser",
                NormalizedUserName = "TESTUSER",
                Email = "testuser@email.com",
                NormalizedEmail = "TESTUSER@EMAIL.COM",
                PasswordHash = "AQAAAAEAACcQAAAAEKof9i25YVCmttE29Fr40Pa4LLOeQeQQQP2NRLv0IGRapPY1pkCbsleOqEHKEtuEtA==",
                SecurityStamp = "YIJZLWUFIIDD3IZSFDD7OQWG6D4QIYPB",
                ConcurrencyStamp = "e432007d-0a54-4332-9212-ca9d7e757275",
                FirstName = "User",
                LastName = "Test"
            });
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("deleteme"));
        if (appUser == null)
            await dbIdentityContext.Users.AddAsync(new AppUser
            {
                Id = "7B697F98-AE31-41E7-BE13-20C63314ABF9",
                UserName = "deleteme",
                NormalizedUserName = "DELETEME",
                Email = "delete@me.com",
                NormalizedEmail = "DELETE@ME.COM",
                PasswordHash = "AQAAAAEAACcQAAAAEKof9i25YVCmttE29Fr40Pa4LLOeQeQQQP2NRLv0IGRapPY1pkCbsleOqEHKEtuEtA==",
                SecurityStamp = "YIJZLWUFIIDD3IZSFDD7OQWG6D4QIYPB",
                ConcurrencyStamp = "8313C9A6-DB7E-469D-8195-732D5808F731",
                FirstName = "Delete",
                LastName = "Me"
            });

        // adminuser (Identity role "Admin"): SHARED and READ-ONLY, used to call admin-only endpoints. The role itself is never deleted by the tests.
        IdentityRole adminRole = await dbIdentityContext.Roles.FirstOrDefaultAsync(r => r.NormalizedName == "ADMIN");
        if (adminRole == null)
        {
            adminRole = new IdentityRole("Admin") { Id = "0D9B6C3A-1E2F-4A5B-8C7D-6E5F4A3B2C1D", NormalizedName = "ADMIN" };
            await dbIdentityContext.Roles.AddAsync(adminRole);
        }
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("adminuser"));
        if (appUser == null)
        {
            await dbIdentityContext.Users.AddAsync(new AppUser
            {
                Id = "A1B2C3D4-E5F6-4A7B-8C9D-0E1F2A3B4C5E",
                UserName = "adminuser",
                NormalizedUserName = "ADMINUSER",
                Email = "admin@email.com",
                NormalizedEmail = "ADMIN@EMAIL.COM",
                EmailConfirmed = true,
                PasswordHash = "AQAAAAEAACcQAAAAEKof9i25YVCmttE29Fr40Pa4LLOeQeQQQP2NRLv0IGRapPY1pkCbsleOqEHKEtuEtA==",
                SecurityStamp = "YIJZLWUFIIDD3IZSFDD7OQWG6D4QIYPB",
                ConcurrencyStamp = "B2C3D4E5-F6A7-4B8C-9D0E-1F2A3B4C5D6E",
                FirstName = "Admin",
                LastName = "User"
            });
            await dbIdentityContext.UserRoles.AddAsync(new IdentityUserRole<string> { UserId = "A1B2C3D4-E5F6-4A7B-8C9D-0E1F2A3B4C5E", RoleId = adminRole.Id });
        }
        User adminUser = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals("A1B2C3D4-E5F6-4A7B-8C9D-0E1F2A3B4C5E"));
        if (adminUser == null)
            await dbContext.Users.AddAsync(new User("Admin", "User", "A1B2C3D4-E5F6-4A7B-8C9D-0E1F2A3B4C5E", "adminuser", "admin@email.com", string.Empty));

        // Seeded users and who may change them (tests run in parallel against one database):
        // - testuser: SHARED and READ-ONLY. Log in / find / generate tokens only; never confirm, change, lock or delete it.
        // - deleteme: owned by AccountsControllerIntegrationTests.CanDeleteUserWithValidAccountDetails (logs in as itself and deletes itself).
        // - refreshreuseuser: owned by AuthControllerIntegrationTests.ReusedRefreshTokenIsRejectedAndRevokesAllRefreshTokens (tokens revoked).
        // - emailconfirmuser: owned by EmailConfirmationCodeTests (email confirmed).
        // - changeemailuser: owned by EmailChangeConfirmationTests (email changed).
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("emailconfirmuser"));
        if (appUser == null)
            await dbIdentityContext.Users.AddAsync(new AppUser
            {
                Id = "9F0E1D2C-3B4A-4C5D-8E6F-7A8B9C0D1E2F",
                UserName = "emailconfirmuser",
                NormalizedUserName = "EMAILCONFIRMUSER",
                Email = "emailconfirm@email.com",
                NormalizedEmail = "EMAILCONFIRM@EMAIL.COM",
                PasswordHash = "AQAAAAEAACcQAAAAEKof9i25YVCmttE29Fr40Pa4LLOeQeQQQP2NRLv0IGRapPY1pkCbsleOqEHKEtuEtA==",
                SecurityStamp = "YIJZLWUFIIDD3IZSFDD7OQWG6D4QIYPB",
                ConcurrencyStamp = "1A2B3C4D-5E6F-4A7B-8C9D-0E1F2A3B4C5D",
                FirstName = "Email",
                LastName = "Confirm"
            });
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("changeemailuser"));
        if (appUser == null)
            await dbIdentityContext.Users.AddAsync(new AppUser
            {
                Id = "2C3D4E5F-6A7B-4C8D-9E0F-1A2B3C4D5E6F",
                UserName = "changeemailuser",
                NormalizedUserName = "CHANGEEMAILUSER",
                Email = "changeemail@email.com",
                NormalizedEmail = "CHANGEEMAIL@EMAIL.COM",
                PasswordHash = "AQAAAAEAACcQAAAAEKof9i25YVCmttE29Fr40Pa4LLOeQeQQQP2NRLv0IGRapPY1pkCbsleOqEHKEtuEtA==",
                SecurityStamp = "YIJZLWUFIIDD3IZSFDD7OQWG6D4QIYPB",
                ConcurrencyStamp = "6F5E4D3C-2B1A-4F0E-9D8C-7B6A5F4E3D2C",
                FirstName = "Change",
                LastName = "Email"
            });

        // Dedicated user for the refresh token reuse test, which revokes all of the user's refresh tokens.
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("refreshreuseuser"));
        if (appUser == null)
            await dbIdentityContext.Users.AddAsync(new AppUser
            {
                Id = "5D3A1B7E-2C4F-4E8A-9B6D-0F1E2A3B4C5D",
                UserName = "refreshreuseuser",
                NormalizedUserName = "REFRESHREUSEUSER",
                Email = "refreshreuse@email.com",
                NormalizedEmail = "REFRESHREUSE@EMAIL.COM",
                PasswordHash = "AQAAAAEAACcQAAAAEKof9i25YVCmttE29Fr40Pa4LLOeQeQQQP2NRLv0IGRapPY1pkCbsleOqEHKEtuEtA==",
                SecurityStamp = "YIJZLWUFIIDD3IZSFDD7OQWG6D4QIYPB",
                ConcurrencyStamp = "0B1C2D3E-4F5A-4B6C-8D7E-9F0A1B2C3D4E",
                FirstName = "Refresh",
                LastName = "Reuse"
            });

        User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals("41532945-599e-4910-9599-0e7402017fbe"));
        if (user == null)
        {
            user = new User("Mickey", "Mouse", "41532945-599e-4910-9599-0e7402017fbe", "testuser", "mickey@email.com", string.Empty);
            //user.Id = 1;
            user.AddRefreshToken("cvVsJXuuvb+gTyz+Rk0mBbitkw3AaLgsLecU3cwsUXU=", "127.0.0.1");
            await dbContext.Users.AddAsync(user);
        }

        user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals("7B697F98-AE31-41E7-BE13-20C63314ABF9"));
        if (user == null)
        {
            user = new User("Delete", "Me", "7B697F98-AE31-41E7-BE13-20C63314ABF9", "deleteme", string.Empty, string.Empty);
            //user1.Id = 2;
            user.AddRefreshToken("whatever", "127.0.0.1");
            await dbContext.Users.AddAsync(user);
        }
        user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals("5D3A1B7E-2C4F-4E8A-9B6D-0F1E2A3B4C5D"));
        if (user == null)
        {
            user = new User("Refresh", "Reuse", "5D3A1B7E-2C4F-4E8A-9B6D-0F1E2A3B4C5D", "refreshreuseuser", "refreshreuse@email.com", string.Empty);
            await dbContext.Users.AddAsync(user);
        }
        await dbIdentityContext.SaveChangesAsync();
        await dbContext.SaveChangesAsync();
    }
    public static async Task CleanUpGrpcTestData(AppIdentityDbContext dbIdentityContext, AppDbContext dbContext)
    {
        AppUser appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("testusergrpc"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }

        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("user1grpc"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }

        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("user2grpc"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }

        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("johndoegrpc"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        // Seeded by PopulateGrpcTestData; normally deleted by CanDeleteUserWithValidAccountDetails, but not if that test didn't run or failed.
        appUser = await dbIdentityContext.Users.FirstOrDefaultAsync(i => i.UserName.Equals("deletemegrpc"));
        if (appUser != null)
        {
            User user = await dbContext.Users.FirstOrDefaultAsync(i => i.IdentityId.Equals(appUser.Id));
            dbIdentityContext.Users.Remove(appUser);
            if (user != null)
                dbContext.Users.Remove(user);
        }
        bool flag = false;
        for (int i = 0; !flag && i < 3; i++)
            try
            {
                // Must be awaited: unawaited, the scope was disposed before the deletes were saved, so leftovers
                // (johndoegrpc, user1grpc, user2grpc) made the next run's registrations fail with DuplicateUserName.
                await dbIdentityContext.SaveChangesAsync();
                await dbContext.SaveChangesAsync();
                flag = true;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                flag = false;
                var entry = ex.Entries.Single();
                //The MSDN examples use Single so I think there will be only one
                //but if you prefer - do it for all entries
                //foreach(var entry in ex.Entries)
                //{
                if (entry.State == EntityState.Deleted)
                    //When EF deletes an item its state is set to Detached
                    //http://msdn.microsoft.com/en-us/data/jj592676.aspx
                    entry.State = EntityState.Detached;
                else
                    entry.OriginalValues.SetValues(entry.GetDatabaseValues());
                //throw; //You may prefer not to resolve when updating
                //}
            }
    }
    public static async Task PopulateGrpcTestData(AppIdentityDbContext dbIdentityContext, AppDbContext dbContext)
    {
        // - testusergrpc: SHARED and READ-ONLY (log in / find only).
        // - deletemegrpc: owned by AccountsServiceIntegrationTests.CanDeleteUserWithValidAccountDetails (deleted).
        await dbIdentityContext.Users.AddAsync(new AppUser
        {
            Id = "CE73A87D-0AA6-4191-B65B-6B49F333E316",
            UserName = "testusergrpc",
            NormalizedUserName = "TESTUSERGRPC",
            Email = "testusergrpc@email.com",
            NormalizedEmail = "TESTUSERGRPC@EMAIL.COM",
            PasswordHash = "AQAAAAEAACcQAAAAEKof9i25YVCmttE29Fr40Pa4LLOeQeQQQP2NRLv0IGRapPY1pkCbsleOqEHKEtuEtA==",
            SecurityStamp = "YIJZLWUFIIDD3IZSFDD7OQWG6D4QIYPB",
            ConcurrencyStamp = "e432007d-0a54-4332-9212-ca9d7e757275",
            FirstName = "Test Grpc",
            LastName = "User"
        });
        await dbIdentityContext.Users.AddAsync(new AppUser
        {
            Id = "3ABE9D63-777C-4865-8FA0-A53A657313D5",
            UserName = "deletemegrpc",
            NormalizedUserName = "DELETEMEGRPC",
            Email = "deletegrpc@me.com",
            NormalizedEmail = "DELETEGRPC@ME.COM",
            PasswordHash = "AQAAAAEAACcQAAAAEKof9i25YVCmttE29Fr40Pa4LLOeQeQQQP2NRLv0IGRapPY1pkCbsleOqEHKEtuEtA==",
            SecurityStamp = "YIJZLWUFIIDD3IZSFDD7OQWG6D4QIYPB",
            ConcurrencyStamp = "8313C9A6-DB7E-469D-8195-732D5808F731",
            FirstName = "Delete Grpc",
            LastName = "Me"
        });

        var user = new User("Test Grpc", "User", "CE73A87D-0AA6-4191-B65B-6B49F333E316", "testusergrpc", "testuser@email.com", string.Empty);
        //user.Id = 1;
        user.AddRefreshToken("cvVsJXuuvb+gTyz+Rk0mBbitkw3AaLgsLecU3cwsUXU=", "127.0.0.1");
        await dbContext.Users.AddAsync(user);

        var user1 = new User("Delete Grpc", "Me", "3ABE9D63-777C-4865-8FA0-A53A657313D5", "deletemegrpc", string.Empty, string.Empty);
        //user1.Id = 2;
        user1.AddRefreshToken("whatever", "127.0.0.1");
        await dbContext.Users.AddAsync(user1);
        await dbIdentityContext.SaveChangesAsync();
        await dbContext.SaveChangesAsync();
    }
}