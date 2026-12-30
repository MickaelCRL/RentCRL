using AutoFixture;
using Moq;
using RentCRL.Domain.Base;
using RentCRL.Application.Users;
using RentCRL.Domain.Users;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Application.Tests.Unit.Users
{
    public class UserServiceTests
    {
        private Mock<IGuidProvider> _guidProviderMock;
        private Mock<IUserRepository> _userRepositoryMock;
        private IUserService _userService;
        private Fixture _fixture;
        

        [SetUp]
        public void Setup()
        {
            _guidProviderMock = new Mock<IGuidProvider>();
            _userRepositoryMock = new Mock<IUserRepository>();
            _userService = new UserService(_guidProviderMock.Object, _userRepositoryMock.Object);
            _fixture = new Fixture();
        }

        [Test]
        public async Task GetUserByEmailAsync_UserExists_ReturnUser()
        {
            // Arrange
            var email = _fixture.CreateEmail();
            var user = UserBuilder
                .Build()
                .Create();

            _userRepositoryMock
                .Setup(repo => repo.GetByEmailAsync(email))
                .ReturnsAsync(user);

            // Act
            var response = await _userService.GetUserByEmailAsync(email);

            // Assert 
            response.Value.ShouldBe(user);
        }

        [Test]
        public async Task GetUserByEmailAsync_UserNotExist_ReturnFailure()
        {
            // arrange
            var email = _fixture.CreateEmail();

            // act
            var response = await _userService.GetUserByEmailAsync(email);

            // assert
            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(UserErrors.CouldNotFindUserWithEmail);
        }

        [Test]
        public async Task CreateUserAsync_EmailNotUsed_CreateUserWithoutRole()
        {
            var id = Guid.NewGuid();
            var email = _fixture.CreateEmail();
            _guidProviderMock.Setup(p => p.NewGuid()).Returns(id);
            _userRepositoryMock.Setup(r => r.AddAsync(It.IsAny<User>())).ReturnsAsync((User user) => user);

            var response = await _userService.CreateUserAsync("auth0", "Jeanne", "Martin", email, "+33612345678");

            response.Value.Id.ShouldBe(id);
            response.Value.Email.ShouldBe(email);
            response.Value.Roles.ShouldBeEmpty();
        }

        [Test]
        public async Task CreateUserAsync_EmailAlreadyUsed_ReturnFailure()
        {
            var user = TenantBuilder.Build().Create();
            _userRepositoryMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

            var response = await _userService.CreateUserAsync("auth0", "Jeanne", "Martin", user.Email, "+33612345678");

            response.Error.ShouldBe(UserErrors.EmailAlreadyExists);
            _userRepositoryMock.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
        }
    }
}
