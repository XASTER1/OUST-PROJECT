#include "graph.h"

#include <algorithm>
#include <deque>
#include <unordered_map>
#include <unordered_set>

namespace oust {

Graph::~Graph() {
    Vertex* vertex = vertices_;
    while (vertex != nullptr) {
        Edge* edge = vertex->Edges;
        while (edge != nullptr) {
            Edge* nextEdge = edge->Next;
            delete edge;
            edge = nextEdge;
        }
        Vertex* nextVertex = vertex->Next;
        delete vertex;
        vertex = nextVertex;
    }
}

Graph::Vertex* Graph::FindVertex(int id) const {
    for (Vertex* vertex = vertices_; vertex != nullptr; vertex = vertex->Next) {
        if (vertex->Id == id) return vertex;
    }
    return nullptr;
}

std::vector<int> Graph::Vertices() const {
    std::vector<int> ids;
    ids.reserve(static_cast<std::size_t>(vertexCount_));
    for (Vertex* vertex = vertices_; vertex != nullptr; vertex = vertex->Next) ids.push_back(vertex->Id);
    std::sort(ids.begin(), ids.end());
    return ids;
}

void Graph::AddVertex(int vertex) {
    if (FindVertex(vertex) != nullptr) return;
    vertices_ = new Vertex(vertex, vertices_);
    ++vertexCount_;
}

void Graph::AddEdge(int from, int to) {
    AddVertex(from);
    AddVertex(to);

    Vertex* source = FindVertex(from);
    for (Edge* edge = source->Edges; edge != nullptr; edge = edge->Next) {
        if (edge->To == to) return;  // الحافة موجودة بالفعل
    }
    source->Edges = new Edge(to, source->Edges);
    ++edgeCount_;
}

std::vector<int> Graph::BFS(int start) const {
    std::vector<int> order;
    const Vertex* source = FindVertex(start);
    if (source == nullptr) return order;

    std::unordered_set<int> visited{start};
    std::deque<int> queue{start};

    while (!queue.empty()) {
        const int vertexId = queue.front();
        queue.pop_front();
        order.push_back(vertexId);

        for (const Edge* edge = FindVertex(vertexId)->Edges; edge != nullptr; edge = edge->Next) {
            if (visited.insert(edge->To).second) queue.push_back(edge->To);
        }
    }
    return order;
}

std::vector<int> Graph::DFS(int start) const {
    std::vector<int> order;
    if (FindVertex(start) == nullptr) return order;

    std::unordered_set<int> visited;
    std::vector<int> stack{start};

    while (!stack.empty()) {
        const int vertexId = stack.back();
        stack.pop_back();
        if (!visited.insert(vertexId).second) continue;
        order.push_back(vertexId);

        // بنجمع الجيران في متجه وندفعهم بالعكس عشان الترتيب يطلع زي ترتيب الإضافة
        std::vector<int> neighbours;
        for (const Edge* edge = FindVertex(vertexId)->Edges; edge != nullptr; edge = edge->Next) {
            neighbours.push_back(edge->To);
        }
        for (auto it = neighbours.rbegin(); it != neighbours.rend(); ++it) {
            if (visited.find(*it) == visited.end()) stack.push_back(*it);
        }
    }
    return order;
}

std::optional<std::vector<int>> Graph::TopologicalSort() const {
    std::unordered_map<int, int> inDegree;
    for (const Vertex* vertex = vertices_; vertex != nullptr; vertex = vertex->Next) inDegree[vertex->Id] = 0;
    for (const Vertex* vertex = vertices_; vertex != nullptr; vertex = vertex->Next) {
        for (const Edge* edge = vertex->Edges; edge != nullptr; edge = edge->Next) {
            auto it = inDegree.find(edge->To);
            if (it != inDegree.end()) ++it->second;
        }
    }

    std::deque<int> queue;
    for (const auto& pair : inDegree) {
        if (pair.second == 0) queue.push_back(pair.first);
    }

    std::vector<int> order;
    order.reserve(static_cast<std::size_t>(vertexCount_));

    while (!queue.empty()) {
        const int vertexId = queue.front();
        queue.pop_front();
        order.push_back(vertexId);

        for (const Edge* edge = FindVertex(vertexId)->Edges; edge != nullptr; edge = edge->Next) {
            auto it = inDegree.find(edge->To);
            if (it == inDegree.end()) continue;
            if (--it->second == 0) queue.push_back(edge->To);
        }
    }

    if (static_cast<int>(order.size()) != vertexCount_) return std::nullopt;  // فيه دورة
    return order;
}

bool Graph::HasCycle() const { return !TopologicalSort().has_value(); }

std::vector<int> Graph::ShortestPath(int start, int target) const {
    if (FindVertex(start) == nullptr || FindVertex(target) == nullptr) return {};
    if (start == target) return {start};

    std::unordered_map<int, int> previous;
    std::unordered_set<int> visited{start};
    std::deque<int> queue{start};

    while (!queue.empty()) {
        const int vertexId = queue.front();
        queue.pop_front();
        for (const Edge* edge = FindVertex(vertexId)->Edges; edge != nullptr; edge = edge->Next) {
            if (!visited.insert(edge->To).second) continue;
            previous[edge->To] = vertexId;
            if (edge->To == target) {
                std::vector<int> path{target};
                int step = target;
                while (previous.find(step) != previous.end()) {
                    step = previous.at(step);
                    path.insert(path.begin(), step);
                }
                return path;
            }
            queue.push_back(edge->To);
        }
    }
    return {};
}

}  // namespace oust
