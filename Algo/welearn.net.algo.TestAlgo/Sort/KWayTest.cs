using welearn.net.algo.piece.Sort;

namespace welearn.net.algo.TestAlgo.Sort;

public class KWayTest {
    public static IEnumerable<object[]> DataTest {
        get {
            yield return [(int[][])[[1, 4, 5], [1, 3, 4], [2, 6]]];
            yield return [(int[][])[[4, 4, 5], [1, 3, 9], [0, 6]]];
            yield return [(int[][])[[2, 4, 10], [9], [0]]];
            yield return [(int[][])[[3, 4, 5], [9], []]];
            yield return [(int[]?[])[null, [9], []]];
        }
    }

    [Theory]
    [MemberData(nameof(DataTest))]
    public void Test(int[]?[] arrays) {
        var arrayList = new List<int>();
        foreach (var arr in arrays) {
            if (arr != null)
                arrayList.AddRange(arr);
        }

        arrayList.Sort();

        var actual = new KWay().Sort(arrays);

        Assert.Equal(arrayList, actual);
    }
}