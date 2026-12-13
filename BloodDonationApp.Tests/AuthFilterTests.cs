using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Moq;
using Xunit;
using BloodDonationApp.Filters;

namespace BloodDonationApp.Tests
{
    public class AuthFilterTests
    {
        private class TestSession : ISession
        {
            private readonly Dictionary<string, byte[]> _store = new();
            public bool IsAvailable => true;
            public string Id => "test-session-id";
            public IEnumerable<string> Keys => _store.Keys;

            public void Clear() => _store.Clear();
            public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            public void Remove(string key) => _store.Remove(key);
            public void Set(string key, byte[] value) => _store[key] = value;
            public bool TryGetValue(string key, out byte[]? value) => _store.TryGetValue(key, out value);
        }

        private class DummyController : Controller { }

        private ActionExecutingContext CreateContext(ISession session)
        {
            var httpContext = new DefaultHttpContext { Session = session };
            var actionDescriptor = new ControllerActionDescriptor
            {
                ControllerName = "Dummy",
                ActionName = "TestAction"
            };
            var actionContext = new ActionContext(httpContext, new RouteData(), actionDescriptor);
            var controller = new DummyController
            {
                ControllerContext = new ControllerContext(actionContext),
                TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
            };

            return new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                new Dictionary<string, object?>(),
                controller
            );
        }

        [Fact]
        public void OnActionExecuting_DonorAttemptsAdminAction_RedirectsToAdminLogin()
        {
            // Arrange
            var session = new TestSession();
            session.SetString("UserRole", "User"); // Donor
            session.SetString("LastActivityAt", DateTime.UtcNow.ToString("o"));

            var context = CreateContext(session);
            var filter = new AuthFilter { RequiredRole = "Admin" };

            // Act
            filter.OnActionExecuting(context);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(context.Result);
            Assert.Equal("AdminLogin", redirectResult.ActionName);
            Assert.Equal("Account", redirectResult.ControllerName);
        }

        [Fact]
        public void OnActionExecuting_AdminAttemptsSuperAdminAction_RedirectsToAdminIndexWithError()
        {
            // Arrange
            var session = new TestSession();
            session.SetString("UserRole", "Admin");
            session.SetString("AdminRole", "Admin"); // General Admin, NOT SuperAdmin
            session.SetString("LastActivityAt", DateTime.UtcNow.ToString("o"));

            var context = CreateContext(session);
            var filter = new AuthFilter { RequiredRole = "SuperAdmin" };

            // Act
            filter.OnActionExecuting(context);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(context.Result);
            Assert.Equal("Index", redirectResult.ActionName);
            Assert.Equal("Admin", redirectResult.ControllerName);

            var controller = Assert.IsType<DummyController>(context.Controller);
            Assert.Equal("Access Denied: Only SuperAdmin is authorized to perform this action.", controller.TempData["ErrorMessage"]);
        }

        [Fact]
        public void OnActionExecuting_ExpiredSession_ClearsSessionAndRedirectsToLogin()
        {
            // Arrange: Session expired over 30 minutes ago
            var session = new TestSession();
            session.SetString("UserRole", "User");
            session.SetString("LastActivityAt", DateTime.UtcNow.AddMinutes(-35).ToString("o"));

            var context = CreateContext(session);
            var filter = new AuthFilter { RequiredRole = "User" };

            // Act
            filter.OnActionExecuting(context);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(context.Result);
            Assert.Equal("UserLogin", redirectResult.ActionName);
            Assert.Equal("Account", redirectResult.ControllerName);

            // Session must have been cleared
            Assert.Null(session.GetString("UserRole"));

            var controller = Assert.IsType<DummyController>(context.Controller);
            Assert.Equal("Session expired due to inactivity.", controller.TempData["ErrorMessage"]);
        }

        [Fact]
        public void OnActionExecuting_SuperAdminAccessingSuperAdminAction_AllowsAccess()
        {
            // Arrange
            var session = new TestSession();
            session.SetString("UserRole", "Admin");
            session.SetString("AdminRole", "SuperAdmin");
            session.SetString("LastActivityAt", DateTime.UtcNow.ToString("o"));

            var context = CreateContext(session);
            var filter = new AuthFilter { RequiredRole = "SuperAdmin" };

            // Act
            filter.OnActionExecuting(context);

            // Assert: context.Result is not set (request continues)
            Assert.Null(context.Result);
        }
    }
}
