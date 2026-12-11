# بناء مشروع بنية البيانات بلغة C++17
# الاستخدام:
#   make          -> يبني الملف التنفيذي
#   make run      -> يبني ويشغّل تجارب القياس
#   make clean    -> يمسح الملف التنفيذي

CXX      ?= g++
CXXFLAGS ?= -std=c++17 -Wall -Wextra -O2
INCLUDES  = -Iinclude

SOURCES = src/main.cpp \
          src/graph.cpp \
          src/university_tree.cpp \
          src/search_algorithms.cpp

HEADERS = include/singly_linked_list.h \
          include/doubly_linked_list.h \
          include/linked_stack.h \
          include/circular_queue.h \
          include/binary_search_tree.h \
          include/hash_table.h \
          include/graph.h \
          include/university_tree.h \
          include/search_algorithms.h \
          include/sort_algorithms.h

TARGET = oust-cpp-datastructures

all: $(TARGET)

$(TARGET): $(SOURCES) $(HEADERS)
	$(CXX) $(CXXFLAGS) $(INCLUDES) $(SOURCES) -o $(TARGET)

run: $(TARGET)
	./$(TARGET)

clean:
	rm -f $(TARGET)

.PHONY: all run clean
