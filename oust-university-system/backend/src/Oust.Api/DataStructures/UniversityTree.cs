namespace Oust.Api.DataStructures;

/// <summary>
/// شجرة هيكل الجامعة: الجامعة ← كلية ← فرقة ← مقرر ← سكشن.
/// مستخدمة في: بناء الهيكل كامل من قاعدة البيانات وعرضه شجرة في لوحة الإدارة،
/// وفي المستشار لمعرفة مسار أي مقرر (كلية/فرقة).
///
/// التعقيد:
///   AddFaculty / AddLevel / AddCourse / AddSection   O(1) للإضافة تحت أب معروف
///   FindFaculty(code)                                O(F)  — F = عدد الكليات (4)
///   FindCourse(code)                                 O(n)  — بحث في الشجرة كلها
///   PreOrder / CountNodes / Height                   O(n)
///   DescribePath(courseCode)                         O(n)
///   المساحة                                          O(n)  — عقدة لكل عنصر
/// </summary>
public class UniversityTree
{
    public sealed class TreeNode
    {
        public string Kind = string.Empty;   // University / Faculty / Level / Course / Section
        public string Code = string.Empty;
        public string Name = string.Empty;
        public int RefId;
        public string Extra = string.Empty;
        public List<TreeNode> Children = new();
    }

    public TreeNode Root { get; } = new() { Kind = "University", Code = "OUST", Name = "جامعة العبور للعلوم والتكنولوجيا" };

    /// <summary>O(1).</summary>
    public TreeNode AddFaculty(string code, string name, int id)
    {
        var node = new TreeNode { Kind = "Faculty", Code = code, Name = name, RefId = id };
        Root.Children.Add(node);
        return node;
    }

    /// <summary>O(1).</summary>
    public TreeNode AddLevel(TreeNode faculty, int number, string name, int id)
    {
        var node = new TreeNode { Kind = "Level", Code = number.ToString(), Name = name, RefId = id };
        faculty?.Children.Add(node);
        return node;
    }

    /// <summary>O(1).</summary>
    public TreeNode AddCourse(TreeNode level, string code, string name, int id, int creditHours)
    {
        var node = new TreeNode
        {
            Kind = "Course", Code = code, Name = name, RefId = id,
            Extra = creditHours + " ساعات"
        };
        level?.Children.Add(node);
        return node;
    }

    /// <summary>O(1).</summary>
    public TreeNode AddSection(TreeNode course, int id, string day, string time, string room)
    {
        var node = new TreeNode
        {
            Kind = "Section", Code = "S-" + id, Name = day + " " + time, RefId = id, Extra = room
        };
        course?.Children.Add(node);
        return node;
    }

    /// <summary>O(F) — عدد الكليات صغير جدًا.</summary>
    public TreeNode FindFaculty(string code) =>
        Root.Children.FirstOrDefault(f => string.Equals(f.Code, code, StringComparison.OrdinalIgnoreCase));

    /// <summary>O(n) — بحث خطي في الشجرة كلها.</summary>
    public TreeNode FindCourse(string code)
    {
        foreach (var faculty in Root.Children)
        {
            foreach (var level in faculty.Children)
            {
                foreach (var course in level.Children)
                {
                    if (string.Equals(course.Code, code, StringComparison.OrdinalIgnoreCase)) return course;
                }
            }
        }
        return null;
    }

    /// <summary>مرور قبلي (الجذر الأول) — O(n).</summary>
    public IEnumerable<TreeNode> PreOrder()
    {
        var stack = new Stack<TreeNode>();
        stack.Push(Root);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            yield return node;
            for (var i = node.Children.Count - 1; i >= 0; i--) stack.Push(node.Children[i]);
        }
    }

    /// <summary>O(n).</summary>
    public int CountNodes() => PreOrder().Count();

    /// <summary>O(n) — أعمق مسار من الجذر.</summary>
    public int Height() => HeightOf(Root);

    private static int HeightOf(TreeNode node)
    {
        if (node == null || node.Children.Count == 0) return node == null ? 0 : 1;
        var max = 0;
        foreach (var child in node.Children) max = Math.Max(max, HeightOf(child));
        return max + 1;
    }

    /// <summary>مسار المقرر: كلية ← فرقة ← مقرر — O(n).</summary>
    public string DescribePath(string courseCode)
    {
        foreach (var faculty in Root.Children)
        {
            foreach (var level in faculty.Children)
            {
                foreach (var course in level.Children)
                {
                    if (string.Equals(course.Code, courseCode, StringComparison.OrdinalIgnoreCase))
                    {
                        return $"{faculty.Name} ← {level.Name} ← {course.Name} ({course.Extra})";
                    }
                }
            }
        }
        return "المقرر مش موجود في الشجرة.";
    }
}
