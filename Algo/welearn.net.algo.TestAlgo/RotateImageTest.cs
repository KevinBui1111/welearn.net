using welearn.net.algo.piece;

namespace welearn.net.algo.TestAlgo;

public class RotateImageTest {
    [Theory]
    [MemberData(nameof(InputTest))]
    public void TestRotate90Clockwise(int[][] matrix, int[][] expected) {
        RotateImage.Rotate90Clockwise(matrix);
        Assert.Equal(expected, matrix);
    }

    public static IEnumerable<object[]> InputTest {
        get {
            var input = new[] {
                new[] { 1, 2, 3 }, new[] { 4, 5, 6 }, new[] { 7, 8, 9 }
            };
            var expect = new[] {
                new[] { 7, 4, 1 }, new[] { 8, 5, 2 }, new[] { 9, 6, 3 }
            };

            yield return [input, expect];

            input = [
                [5, 1, 9, 11], [2, 4, 8, 10], [13, 3, 6, 7], [15, 14, 12, 16]
            ];
            expect = [
                [15, 13, 2, 5], [14, 3, 4, 1], [12, 6, 8, 9], [16, 7, 10, 11]
            ];

            yield return [input, expect];
        }
    }
}