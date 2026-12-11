#include "university_tree.h"

#include <cctype>

namespace oust {
namespace {

// مكافئ StringComparison.OrdinalIgnoreCase للأكواد اللاتينية (زي ما الـ C# بتعمل).
bool EqualsIgnoreCase(const std::string& left, const std::string& right) {
    if (left.size() != right.size()) return false;
    for (std::size_t i = 0; i < left.size(); ++i) {
        const unsigned char a = static_cast<unsigned char>(left[i]);
        const unsigned char b = static_cast<unsigned char>(right[i]);
        if (std::toupper(a) != std::toupper(b)) return false;
    }
    return true;
}

int HeightOf(const UniversityTree::TreeNode* node) {
    if (node == nullptr || node->Children.empty()) return node == nullptr ? 0 : 1;
    int max = 0;
    for (const UniversityTree::TreeNode* child : node->Children) {
        const int height = HeightOf(child);
        if (height > max) max = height;
    }
    return max + 1;
}

}  // namespace

UniversityTree::UniversityTree() {
    root_ = new TreeNode();
    root_->Kind = "University";
    root_->Code = "OUST";
    root_->Name = "جامعة العبور للعلوم والتكنولوجيا";
}

UniversityTree::~UniversityTree() { delete root_; }

UniversityTree::TreeNode* UniversityTree::AddFaculty(const std::string& code, const std::string& name, int id) {
    TreeNode* node = new TreeNode();
    node->Kind = "Faculty";
    node->Code = code;
    node->Name = name;
    node->RefId = id;
    root_->Children.push_back(node);
    return node;
}

UniversityTree::TreeNode* UniversityTree::AddLevel(TreeNode* faculty, int number, const std::string& name, int id) {
    TreeNode* node = new TreeNode();
    node->Kind = "Level";
    node->Code = std::to_string(number);
    node->Name = name;
    node->RefId = id;
    if (faculty != nullptr) faculty->Children.push_back(node);
    return node;
}

UniversityTree::TreeNode* UniversityTree::AddCourse(TreeNode* level, const std::string& code, const std::string& name,
                                                    int id, int creditHours) {
    TreeNode* node = new TreeNode();
    node->Kind = "Course";
    node->Code = code;
    node->Name = name;
    node->RefId = id;
    node->Extra = std::to_string(creditHours) + " ساعات";
    if (level != nullptr) level->Children.push_back(node);
    return node;
}

UniversityTree::TreeNode* UniversityTree::AddSection(TreeNode* course, int id, const std::string& day,
                                                     const std::string& time, const std::string& room) {
    TreeNode* node = new TreeNode();
    node->Kind = "Section";
    node->Code = "S-" + std::to_string(id);
    node->Name = day + " " + time;
    node->RefId = id;
    node->Extra = room;
    if (course != nullptr) course->Children.push_back(node);
    return node;
}

UniversityTree::TreeNode* UniversityTree::FindFaculty(const std::string& code) const {
    for (TreeNode* faculty : root_->Children) {
        if (EqualsIgnoreCase(faculty->Code, code)) return faculty;
    }
    return nullptr;
}

UniversityTree::TreeNode* UniversityTree::FindCourse(const std::string& code) const {
    for (TreeNode* faculty : root_->Children) {
        for (TreeNode* level : faculty->Children) {
            for (TreeNode* course : level->Children) {
                if (EqualsIgnoreCase(course->Code, code)) return course;
            }
        }
    }
    return nullptr;
}

std::vector<UniversityTree::TreeNode*> UniversityTree::PreOrder() const {
    std::vector<TreeNode*> nodes;
    std::vector<TreeNode*> stack{root_};
    while (!stack.empty()) {
        TreeNode* node = stack.back();
        stack.pop_back();
        nodes.push_back(node);
        for (auto it = node->Children.rbegin(); it != node->Children.rend(); ++it) stack.push_back(*it);
    }
    return nodes;
}

int UniversityTree::CountNodes() const { return static_cast<int>(PreOrder().size()); }

int UniversityTree::Height() const { return HeightOf(root_); }

std::string UniversityTree::DescribePath(const std::string& courseCode) const {
    for (TreeNode* faculty : root_->Children) {
        for (TreeNode* level : faculty->Children) {
            for (TreeNode* course : level->Children) {
                if (EqualsIgnoreCase(course->Code, courseCode)) {
                    return faculty->Name + " ← " + level->Name + " ← " + course->Name + " (" + course->Extra + ")";
                }
            }
        }
    }
    return "المقرر مش موجود في الشجرة.";
}

}  // namespace oust
