using Cbrain.Application.Interfaces;
using Cbrain.Domain.Entities;
using Cbrain.Infrastructure.External.Python;
using Cbrain.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Cbrain.Application.Services.Tests
{
    [TestClass]
    public class ChatServiceTests
    {
        private ApplicationDbContext CreateInMemoryDbContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .Options;

            return new ApplicationDbContext(options);
        }

        private ChatService CreateService(ApplicationDbContext dbContext)
        {
            var logger = new NullLogger<ChatService>();

            // Temporarily inject nulls for services not used in these tests
            var summary = new Mock<ISummaryService>();
            summary
                .Setup(x => x.UpdateSessionSummaryIfNeededAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<int>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            PythonAiClient python = null!;
            var llmSelectionResolver = new Mock<ILlmSelectionResolver>();

            return new ChatService(dbContext, logger, summary.Object, python, llmSelectionResolver.Object);
        }


        private KnowledgeBase SeedKnowledgeBase(ApplicationDbContext db, int organizationId)
        {
            var kb = new KnowledgeBase
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                Name = "Test KB",
                Description = "Test KB",
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            db.KnowledgeBases.Add(kb);
            db.SaveChanges();

            return kb;
        }

        [TestMethod]
        public void ChatService_CanBeConstructed()
        {
            // Arrange
            using var db = CreateInMemoryDbContext(nameof(ChatService_CanBeConstructed));

            // Act
            var service = CreateService(db);

            // Assert
            Assert.IsNotNull(service);
        }

        #region CreateSessionAsync

        #endregion

        #region AddUserMessageAsync

        [TestMethod]
        public async Task AddUserMessageAsync_ValidSession_AddsMessageAndUpdatesLastActivity()
        {
            // Arrange
            var dbName = nameof(AddUserMessageAsync_ValidSession_AddsMessageAndUpdatesLastActivity);
            await using var db = CreateInMemoryDbContext(dbName);
            var service = CreateService(db);

            const int organizationId = 1;
            var kb = SeedKnowledgeBase(db, organizationId);

            var session = new ChatSession
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                KnowledgeBaseId = kb.Id,
                UserId = "user-123",
                Mode = "chat",
                Title = "Test session",
                CreatedAt = DateTime.UtcNow.AddMinutes(-10),
                LastActivityAt = DateTime.UtcNow.AddMinutes(-10),
                IsDeleted = false
            };

            db.ChatSessions.Add(session);
            await db.SaveChangesAsync();

            var messageContent = "Hello, world!";
            var beforeLastActivity = session.LastActivityAt;

            // Act
            var result = await service.AddUserMessageAsync(
                session.Id,
                organizationId,
                "user-123",
                messageContent,
                CancellationToken.None);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(session.Id, result.SessionId);
            Assert.AreEqual(messageContent, result.Content);

            var messagesInDb = await db.ChatMessages.Where(m => m.SessionId == session.Id).ToListAsync();
            Assert.AreEqual(1, messagesInDb.Count);
            Assert.AreEqual(messageContent, messagesInDb[0].Content);

            var sessionInDb = await db.ChatSessions.FirstAsync(s => s.Id == session.Id);
            Assert.IsTrue(sessionInDb.LastActivityAt >= beforeLastActivity);
        }

        [TestMethod]
        public async Task AddUserMessageAsync_InvalidSession_ThrowsInvalidOperationException()
        {
            // Arrange
            var dbName = nameof(AddUserMessageAsync_InvalidSession_ThrowsInvalidOperationException);
            await using var db = CreateInMemoryDbContext(dbName);
            var service = CreateService(db);

            const int organizationId = 1;
            var nonExistingSessionId = Guid.NewGuid();

            // Act & Assert
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
                service.AddUserMessageAsync(
                    nonExistingSessionId,
                    organizationId,
                    "user-123",
                    "Hello",
                    CancellationToken.None));
        }

        #endregion

        #region AddAssistantMessageAsync

        [TestMethod]
        public async Task AddAssistantMessageAsync_ValidSession_AddsMessageAndUpdatesLastActivity()
        {
            // Arrange
            var dbName = nameof(AddAssistantMessageAsync_ValidSession_AddsMessageAndUpdatesLastActivity);
            await using var db = CreateInMemoryDbContext(dbName);
            var service = CreateService(db);

            const int organizationId = 1;
            var kb = SeedKnowledgeBase(db, organizationId);

            var session = new ChatSession
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                KnowledgeBaseId = kb.Id,
                UserId = "user-123",
                Mode = "chat",
                Title = "Test session",
                CreatedAt = DateTime.UtcNow.AddMinutes(-10),
                LastActivityAt = DateTime.UtcNow.AddMinutes(-10),
                IsDeleted = false
            };

            db.ChatSessions.Add(session);
            await db.SaveChangesAsync();

            var messageContent = "Assistant reply";
            var beforeLastActivity = session.LastActivityAt;

            // Act
            var result = await service.AddAssistantMessageAsync(
                session.Id,
                organizationId,
                messageContent,
                CancellationToken.None);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(session.Id, result.SessionId);
            Assert.AreEqual(messageContent, result.Content);

            var messagesInDb = await db.ChatMessages.Where(m => m.SessionId == session.Id).ToListAsync();
            Assert.AreEqual(1, messagesInDb.Count);
            Assert.AreEqual(messageContent, messagesInDb[0].Content);

            var sessionInDb = await db.ChatSessions.FirstAsync(s => s.Id == session.Id);
            Assert.IsTrue(sessionInDb.LastActivityAt >= beforeLastActivity);
        }

        [TestMethod]
        public async Task AddAssistantMessageAsync_InvalidSession_ThrowsInvalidOperationException()
        {
            // Arrange
            var dbName = nameof(AddAssistantMessageAsync_InvalidSession_ThrowsInvalidOperationException);
            await using var db = CreateInMemoryDbContext(dbName);
            var service = CreateService(db);

            const int organizationId = 1;
            var nonExistingSessionId = Guid.NewGuid();

            // Act & Assert
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
                service.AddAssistantMessageAsync(
                    nonExistingSessionId,
                    organizationId,
                    "Hello from assistant",
                    CancellationToken.None));
        }

        #endregion

        #region GetSessionWithMessagesAsync

        [TestMethod]
        public async Task GetSessionWithMessagesAsync_ReturnsSessionAndMessages()
        {
            // Arrange
            var dbName = nameof(GetSessionWithMessagesAsync_ReturnsSessionAndMessages);
            await using var db = CreateInMemoryDbContext(dbName);
            var service = CreateService(db);

            const int organizationId = 1;
            string userId = "1234";
            var kb = SeedKnowledgeBase(db, organizationId);

            var session = new ChatSession
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                KnowledgeBaseId = kb.Id,
                UserId = "user-123",
                Mode = "chat",
                Title = "Test session",
                CreatedAt = DateTime.UtcNow.AddMinutes(-30),
                LastActivityAt = DateTime.UtcNow.AddMinutes(-5),
                IsDeleted = false
            };

            db.ChatSessions.Add(session);

            var msg1 = new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = session.Id,
                Role = "user",
                Content = "Hi",
                UserId = "user-123",
                CreatedAt = DateTime.UtcNow.AddMinutes(-20),
                IsDeleted = false
            };

            var msg2 = new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = session.Id,
                Role = "assistant",
                Content = "Hello there",
                UserId = null,
                CreatedAt = DateTime.UtcNow.AddMinutes(-10),
                IsDeleted = false
            };

            db.ChatMessages.AddRange(msg1, msg2);
            await db.SaveChangesAsync();

            // Act
            var result = await service.GetSessionWithMessagesAsync(
                session.Id,
                organizationId,
                userId,
                lastNMessages: null,
                CancellationToken.None);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(session.Id, result.Session.Id);
            Assert.AreEqual(2, result.Messages.Count);
            Assert.AreEqual("Hi", result.Messages[0].Content);
            Assert.AreEqual("Hello there", result.Messages[1].Content);
        }

        [TestMethod]
        public async Task GetSessionWithMessagesAsync_InvalidSession_ThrowsInvalidOperationException()
        {
            // Arrange
            var dbName = nameof(GetSessionWithMessagesAsync_InvalidSession_ThrowsInvalidOperationException);
            await using var db = CreateInMemoryDbContext(dbName);
            var service = CreateService(db);

            const int organizationId = 1;
            string userId = "1234";

            // Act & Assert
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
                service.GetSessionWithMessagesAsync(
                    Guid.NewGuid(),
                    organizationId,
                    userId,
                    lastNMessages: null,
                    CancellationToken.None));
        }

        #endregion

        #region GetSessionsAsync (paging)

        [TestMethod]
        public async Task GetSessionsAsync_AppliesPaginationAndSearch()
        {
            // Arrange
            var dbName = nameof(GetSessionsAsync_AppliesPaginationAndSearch);
            await using var db = CreateInMemoryDbContext(dbName);
            var service = CreateService(db);

            const int organizationId = 1;
            var kb = SeedKnowledgeBase(db, organizationId);

            for (int i = 0; i < 10; i++)
            {
                var session = new ChatSession
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = organizationId,
                    KnowledgeBaseId = kb.Id,
                    UserId = $"user-{i}",
                    Mode = "chat",
                    Title = (i < 5) ? $"Match session {i}" : $"Other session {i}",
                    CreatedAt = DateTime.UtcNow.AddMinutes(-60 + i),
                    LastActivityAt = DateTime.UtcNow.AddMinutes(-60 + i),
                    IsDeleted = false
                };
                db.ChatSessions.Add(session);
            }

            await db.SaveChangesAsync();

            // Act
            var result = await service.GetSessionsAsync(
                organizationId,
                pageNumber: 1,
                pageSize: 2,
                search: "Match",
                knowledgeBaseId: null,
                modelProvider: null,
                cancellationToken: CancellationToken.None);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(2, result.Items.Count);
            Assert.IsTrue(result.TotalCount >= 5);
            Assert.IsTrue(result.Items.All(s => s.Title != null && s.Title.Contains("Match")));
        }

        #endregion

        #region GetSessionsForUserAsync

        [TestMethod]
        public async Task GetSessionsForUserAsync_ReturnsSessionsForUser()
        {
            // Arrange
            var dbName = nameof(GetSessionsForUserAsync_ReturnsSessionsForUser);
            await using var db = CreateInMemoryDbContext(dbName);
            var service = CreateService(db);

            const int organizationId = 1;
            var kb = SeedKnowledgeBase(db, organizationId);

            var targetUserId = "user-123";

            var session1 = new ChatSession
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                KnowledgeBaseId = kb.Id,
                UserId = targetUserId,
                Mode = "chat",
                Title = "User session 1",
                CreatedAt = DateTime.UtcNow.AddMinutes(-20),
                LastActivityAt = DateTime.UtcNow.AddMinutes(-10),
                IsDeleted = false
            };

            var session2 = new ChatSession
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                KnowledgeBaseId = kb.Id,
                UserId = "other-user",
                Mode = "chat",
                Title = "Other session",
                CreatedAt = DateTime.UtcNow.AddMinutes(-30),
                LastActivityAt = DateTime.UtcNow.AddMinutes(-15),
                IsDeleted = false
            };

            db.ChatSessions.AddRange(session1, session2);
            await db.SaveChangesAsync();

            // Act
            var result = await service.GetSessionsForUserAsync(
                organizationId,
                targetUserId,
                CancellationToken.None);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(targetUserId, result[0].OrganizationId == organizationId ? session1.UserId : null);
        }

        #endregion

        #region SoftDeleteSessionAsync

        [TestMethod]
        public async Task SoftDeleteSessionAsync_MarksSessionAndMessagesDeleted()
        {
            // Arrange
            var dbName = nameof(SoftDeleteSessionAsync_MarksSessionAndMessagesDeleted);
            await using var db = CreateInMemoryDbContext(dbName);
            var service = CreateService(db);

            const int organizationId = 1;
            var kb = SeedKnowledgeBase(db, organizationId);

            var session = new ChatSession
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                KnowledgeBaseId = kb.Id,
                UserId = "user-123",
                Mode = "chat",
                Title = "Session to delete",
                CreatedAt = DateTime.UtcNow,
                LastActivityAt = DateTime.UtcNow,
                IsDeleted = false
            };

            db.ChatSessions.Add(session);

            var msg1 = new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = session.Id,
                Role = "user",
                Content = "Hi",
                UserId = "user-123",
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            var msg2 = new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = session.Id,
                Role = "assistant",
                Content = "Hello",
                UserId = null,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            db.ChatMessages.AddRange(msg1, msg2);
            await db.SaveChangesAsync();

            // Act
            await service.SoftDeleteSessionAsync(
                session.Id,
                organizationId,
                "admin-user",
                CancellationToken.None);

            // Assert
            var sessionInDb = await db.ChatSessions
                .IgnoreQueryFilters()
                .FirstAsync(s => s.Id == session.Id);

            Assert.IsTrue(sessionInDb.IsDeleted);

            var messagesInDb = await db.ChatMessages
                .IgnoreQueryFilters()
                .Where(m => m.SessionId == session.Id)
                .ToListAsync();

            Assert.IsTrue(messagesInDb.Count > 0);
            Assert.IsTrue(messagesInDb.All(m => m.IsDeleted));
        }


        #endregion
    }
}
