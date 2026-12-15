using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MongoDB.Driver;
using Moq;

namespace api.Tests
{
    public static class MongoMockHelper
    {
        public static IAsyncCursor<T> CreateCursor<T>(IEnumerable<T> items)
        {
            var cursorMock = new Mock<IAsyncCursor<T>>();
            var list = new List<T>(items);
            var isFirst = true;

            cursorMock.Setup(x => x.MoveNext(It.IsAny<CancellationToken>()))
                .Returns(() =>
                {
                    if (isFirst)
                    {
                        isFirst = false;
                        return true;
                    }
                    return false;
                });

            var isFirstAsync = true;
            cursorMock.Setup(x => x.MoveNextAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(() =>
                {
                    if (isFirstAsync)
                    {
                        isFirstAsync = false;
                        return true;
                    }
                    return false;
                });

            cursorMock.Setup(x => x.Current).Returns(list);
            return cursorMock.Object;
        }

        public static void SetupFind<T>(Mock<IMongoCollection<T>> collectionMock, IEnumerable<T> items)
        {
            collectionMock.Setup(x => x.FindSync(
                It.IsAny<FilterDefinition<T>>(),
                It.IsAny<FindOptions<T, T>>(),
                It.IsAny<CancellationToken>()
            )).Returns(() => CreateCursor(items));

            collectionMock.Setup(x => x.FindAsync(
                It.IsAny<FilterDefinition<T>>(),
                It.IsAny<FindOptions<T, T>>(),
                It.IsAny<CancellationToken>()
            )).ReturnsAsync(() => CreateCursor(items));
        }
    }
}
