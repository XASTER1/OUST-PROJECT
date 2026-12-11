#pragma once
// شجرة هيكل الجامعة: الجامعة ← كلية ← فرقة ← مقرر ← سكشن — ترجمة مباشرة من
// Oust.Api/DataStructures/UniversityTree.cs
//
// مستخدمة في: بناء الهيكل كامل من قاعدة البيانات وعرضه شجرة في لوحة الإدارة،
// وفي المستشار لمعرفة مسار أي مقرر (كلية/فرقة).
//
// التعقيد:
//   AddFaculty / AddLevel / AddCourse / AddSection O(1) تحت أب معروف
//   FindFaculty(code) O(F) · FindCourse(code) O(n) · PreOrder / CountNodes / Height O(n)
//   DescribePath(courseCode) O(n) · المساحة O(n)

#include <string>
#include <vector>

namespace oust {

class UniversityTree {
public:
    struct TreeNode {
        std::string Kind;  // University / Faculty / Level / Course / Section
        std::string Code;
        std::string Name;
        int RefId = 0;
        std::string Extra;
        std::vector<TreeNode*> Children;

        ~TreeNode() {
            for (TreeNode* child : Children) delete child;
        }
    };

    UniversityTree();
    ~UniversityTree();

    // الشجرة تملك عقدها — النسخ بالمرجع حذف مزدوج.
    UniversityTree(const UniversityTree&) = delete;
    UniversityTree& operator=(const UniversityTree&) = delete;

    TreeNode* Root() const { return root_; }

    /// O(1).
    TreeNode* AddFaculty(const std::string& code, const std::string& name, int id);

    /// O(1).
    TreeNode* AddLevel(TreeNode* faculty, int number, const std::string& name, int id);

    /// O(1).
    TreeNode* AddCourse(TreeNode* level, const std::string& code, const std::string& name, int id, int creditHours);

    /// O(1).
    TreeNode* AddSection(TreeNode* course, int id, const std::string& day, const std::string& time,
                         const std::string& room);

    /// O(F) — عدد الكليات صغير جدًا.
    TreeNode* FindFaculty(const std::string& code) const;

    /// O(n) — بحث خطي في الشجرة كلها.
    TreeNode* FindCourse(const std::string& code) const;

    /// مرور قبلي (الجذر الأول) — O(n).
    std::vector<TreeNode*> PreOrder() const;

    /// O(n).
    int CountNodes() const;

    /// O(n) — أعمق مسار من الجذر.
    int Height() const;

    /// مسار المقرر: كلية ← فرقة ← مقرر — O(n).
    std::string DescribePath(const std::string& courseCode) const;

private:
    TreeNode* root_ = nullptr;
};

}  // namespace oust
