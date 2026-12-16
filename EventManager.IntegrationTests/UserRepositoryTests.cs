using EventManager.Application.Repositories;
using EventManager.Domain.Models;
using EventManager.Domain.Models.Exceptions;
using EventManager.Infrastructure.DbContexts;
using EventManager.IntegrationTests.Factories;
using EventManager.IntegrationTests.Fixtures;
using EventManager.IntegrationTests.TestData;
using Microsoft.EntityFrameworkCore;

namespace EventManager.IntegrationTests;

public class UserRepositoryTests(PostgreSqlContainerFixture fixture) : PostgreSqlTestBase(fixture)
{
    private static IUserRepository CreateUserRepository(AppDbContext context) => ServiceFactory.CreateUserRepository(context);

    [Fact]
    public async Task Create_NewUser_Success()
    {
        // Arrange
        var newUser = UserDataBuilder.CreateUser();
        using var repositoryContext = CreateDbContext();
        var repository = CreateUserRepository(repositoryContext);

        // Act
        await repository.AddAsync(newUser);
        await repository.SaveChangesAsync();

        // Assert
        using var assertContext = CreateDbContext();
        var createdUser = await assertContext.Users.FirstOrDefaultAsync(u => u.Id == newUser.Id);
        Assert.NotNull(createdUser);
        Assert.Equal(createdUser.Login, createdUser.Login);
    }

    [Fact]
    public async Task Create_UserWithExistedId_ThrowsException()
    {
        // Arrange
        using var arrangeContext = CreateDbContext();
        var existedUser = UserDataBuilder.CreateUser();
        await arrangeContext.Users.AddAsync(existedUser);
        await arrangeContext.SaveChangesAsync();
        var newUser = UserDataBuilder.CreateUser(id: existedUser.Id);
        using var repositoryContext = CreateDbContext();
        var repository = CreateUserRepository(repositoryContext);

        // Act
        await repository.AddAsync(newUser);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync());

        // Assert
        Assert.NotNull(exception);
        Assert.Contains("duplicate key value violates unique constraint \"pk_users\"", exception?.InnerException?.Message);
    }

    [Fact]
    public async Task Create_UserWithExistedLogin_ThrowsException()
    {
        // Arrange
        using var arrangeContext = CreateDbContext();
        var existedUser = UserDataBuilder.CreateUser();
        await arrangeContext.Users.AddAsync(existedUser);
        await arrangeContext.SaveChangesAsync();
        var newUser = UserDataBuilder.CreateUser(login: existedUser.Login);
        using var repositoryContext = CreateDbContext();
        var repository = CreateUserRepository(repositoryContext);

        // Act
        await repository.AddAsync(newUser);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync());

        // Assert
        Assert.NotNull(exception);
        Assert.Contains("duplicate key value violates unique constraint \"ix_users_login\"", exception?.InnerException?.Message);
    }

    [Fact]
    public async Task Create_UserWithNullLogin_ThrowsException()
    {
        // Arrange
        var newUser = UserDataBuilder.CreateUser();
        newUser.Login = null!;
        using var repositoryContext = CreateDbContext();
        var repository = CreateUserRepository(repositoryContext);

        // Act
        await repository.AddAsync(newUser);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync());

        // Assert
        Assert.NotNull(exception);
        Assert.Contains("null value in column \"login\" of relation \"users\" violates not-null constraint", exception?.InnerException?.Message);
    }

    [Fact]
    public async Task Create_UserWithLoginExceeds50Characters_ThrowsException()
    {
        // Arrange
        var newUser = UserDataBuilder.CreateUser(login: RandomDataBuilder.CreateRandomString(51));
        using var repositoryContext = CreateDbContext();
        var repository = CreateUserRepository(repositoryContext);

        // Act
        await repository.AddAsync(newUser);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync());

        // Assert
        Assert.NotNull(exception);
        Assert.Contains("value too long for type character varying(50)", exception?.InnerException?.Message);
    }

    [Fact]
    public async Task Create_UserWithNullPasswordHash_ThrowsException()
    {
        // Arrange
        var newUser = UserDataBuilder.CreateUser();
        newUser.PasswordHash = null!;
        using var repositoryContext = CreateDbContext();
        var repository = CreateUserRepository(repositoryContext);

        // Act
        await repository.AddAsync(newUser);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync());

        // Assert
        Assert.NotNull(exception);
        Assert.Contains("null value in column \"password_hash\" of relation \"users\" violates not-null constraint", exception?.InnerException?.Message);
    }

    [Fact]
    public async Task GetByLogin_ExistedUser_ReturnsExpected()
    {
        // Arrange
        using var arrangeContext = CreateDbContext();
        var existedUser = UserDataBuilder.CreateUser();
        await arrangeContext.Users.AddAsync(existedUser);
        await arrangeContext.SaveChangesAsync();
        using var repositoryContext = CreateDbContext();
        var repository = CreateUserRepository(repositoryContext);

        // Act
        var user = await repository.GetAsync(existedUser.Login);

        // Assert
        Assert.NotNull(user);
        Assert.Equal(existedUser.Id, user.Id);
        Assert.Equal(existedUser.Login, user.Login);
    }

    [Fact]
    public async Task GetByLogin_ExistedUserWithBookings_ReturnsBookingReferences()
    {
        // Arrange
        using var arrangeContext = CreateDbContext();
        var @event = EventDataBuilder.CreateEvent();
        var existedUser = UserDataBuilder.CreateUser();
        var existedBookings = new List<Booking>()
        {
            BookingDataBuilder.CreateBooking(eventId: @event.Id, userId: existedUser.Id),
            BookingDataBuilder.CreateBooking(eventId: @event.Id, userId: existedUser.Id),
            BookingDataBuilder.CreateBooking(eventId: @event.Id, userId: existedUser.Id)
        };
        await arrangeContext.Events.AddAsync(@event);
        await arrangeContext.Users.AddAsync(existedUser);
        await arrangeContext.Bookings.AddRangeAsync(existedBookings);
        await arrangeContext.SaveChangesAsync();
        using var repositoryContext = CreateDbContext();
        var repository = CreateUserRepository(repositoryContext);

        // Act
        var user = await repository.GetAsync(existedUser.Login, withBookings: true);

        // Assert
        Assert.NotNull(user);
        Assert.Equal(existedUser.Id, user.Id);
        Assert.Equal(existedUser.Login, user.Login);
        Assert.Equal(existedBookings.Select(b => b.Id).Order(), @event.Bookings.Select(b => b.Id).Order());
    }

    [Fact]
    public async Task GetByLogin_NotExistedUser_ThrowsException()
    {
        // Arrange
        var notExistedLogin = Guid.NewGuid().ToString();
        using var repositoryContext = CreateDbContext();
        var repository = CreateUserRepository(repositoryContext);

        // Act
        var exception = await Assert.ThrowsAsync<NotFoundException>(() => repository.GetAsync(notExistedLogin));

        // Assert
        Assert.NotNull(exception);
        Assert.Contains($"User '{notExistedLogin}' not found", exception.Message);
    }

    [Fact]
    public async Task GetByLogin_NotExistedUserWithAllowNotFoundParameter_ReturnsNull()
    {
        // Arrange
        var notExistedLogin = Guid.NewGuid().ToString();
        using var repositoryContext = CreateDbContext();
        var repository = CreateUserRepository(repositoryContext);

        // Act
        var user = await repository.GetAsync(notExistedLogin, allowNotFound: true);

        // Assert
        Assert.Null(user);
    }

    [Fact]
    public async Task SaveChanges_UpdateExistedUser_Success()
    {
        // Arrange
        using var arrangeContext = CreateDbContext();
        var userId = Guid.NewGuid();
        await arrangeContext.Users.AddAsync(UserDataBuilder.CreateUser(id: userId));
        await arrangeContext.SaveChangesAsync();
        using var actContext = CreateDbContext();
        var repository = CreateUserRepository(actContext);

        // Act
        var existedUser = await actContext.Users.FirstAsync(e => e.Id == userId);
        var newLogin = "new_login";
        existedUser.Login = newLogin;
        await repository.SaveChangesAsync();

        // Assert
        using var assertContext = CreateDbContext();
        var updatedUser = await assertContext.Users.FirstOrDefaultAsync(e => e.Id == userId);
        Assert.NotNull(updatedUser);
        Assert.Equal(newLogin, updatedUser.Login);
    }
}
