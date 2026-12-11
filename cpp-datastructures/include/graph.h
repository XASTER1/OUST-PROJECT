#pragma once
// رسم بياني موجّه بقائمة تجاور — ترجمة مباشرة من Oust.Api/DataStructures/Graph.cs
//
// مستخدم في: رسم المتطلبات السابقة بين المقررات — BFS لأقصر سلسلة متطلبات،
// DFS و TopologicalSort لترتيب دراسة مقترح، وكشف الدواير.
//
// قائمة التجاور نفسها مكتوبة بأيدينا: قائمة مترابطة من الرؤوس، وكل رأس شايل
// قائمة مترابطة من الحواف الخارجة منه. الـ STL بيستخدم هنا كأدوات مساعدة بس
// (مصفوفات نتايج، وعلامات زيارة) مش كبنية الجراف نفسه.
//
// التعقيد:
//   AddVertex / AddEdge O(V) للبحث عن الرأس (عدد المقررات صغير) · BFS / DFS O(V + E)
//   TopologicalSort O(V + E) · HasCycle O(V + E) · ShortestPath (BFS) O(V + E)
//   المساحة O(V + E)

#include <optional>
#include <vector>

namespace oust {

class Graph {
private:
    struct Edge {
        int To;
        Edge* Next;
        Edge(int to, Edge* next) : To(to), Next(next) {}
    };

    struct Vertex {
        int Id;
        Edge* Edges;
        Vertex* Next;
        Vertex(int id, Vertex* next) : Id(id), Edges(nullptr), Next(next) {}
    };

    Vertex* vertices_ = nullptr;
    int vertexCount_ = 0;
    int edgeCount_ = 0;

    Vertex* FindVertex(int id) const;

public:
    Graph() = default;
    ~Graph();

    // الجراف بيملك عقد الحواف، فالنسخ بالمرجع حذف مزدوج.
    Graph(const Graph&) = delete;
    Graph& operator=(const Graph&) = delete;

    int VertexCount() const { return vertexCount_; }
    int EdgeCount() const { return edgeCount_; }

    /// كل الرؤوس مرتّبة تصاعديًا.
    std::vector<int> Vertices() const;

    /// O(V) — بنضيف رأس لو مش موجود.
    void AddVertex(int vertex);

    /// O(V) — إضافة حافة من from إلى to (موجّهة).
    void AddEdge(int from, int to);

    /// اتساع أولًا — O(V + E). بيطلع العقد بترتيب المسافة من نقطة البداية.
    std::vector<int> BFS(int start) const;

    /// عمق أولًا (بمكدس صريح) — O(V + E).
    std::vector<int> DFS(int start) const;

    /// ترتيب طوبولوجي (خوارزمية Kahn) — O(V + E).
    /// بيرجع nullopt لو فيه دورة (في الـ C# بترجع null).
    std::optional<std::vector<int>> TopologicalSort() const;

    /// كشف الدواير — O(V + E) عن طريق الترتيب الطوبولوجي.
    bool HasCycle() const;

    /// أقصر مسار (أقل عدد خطوات) من start لـ target بـ BFS — O(V + E).
    /// بيرجع متجه فاضي لو مفيش مسار.
    std::vector<int> ShortestPath(int start, int target) const;
};

}  // namespace oust
