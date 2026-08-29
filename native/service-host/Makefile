ifndef MSYSTEM
	CPREFIX = x86_64-w64-mingw32-
endif

# Where goodbyedpi.dll and its import lib (libgoodbyedpi.dll.a, produced by
# `make dll` in that directory) live.
GOODBYEDPI_SRC = ../../external/GoodbyeDPI/src

TARGET = Sealed.EngineService.exe
CC = $(CPREFIX)gcc

CFLAGS = -std=c99 -pipe -O2 -D_FORTIFY_SOURCE=2 -fstack-protector \
         -Wall -Wextra -Wpedantic
LDFLAGS = -fstack-protector -Wl,-O1,--dynamicbase,--nxcompat,--as-needed
LIBS = -L$(GOODBYEDPI_SRC) -l:libgoodbyedpi.dll.a -ladvapi32

ifdef BIT64
	LDFLAGS += -Wl,--high-entropy-va
else
	CFLAGS += -m32
	LDFLAGS += -m32
endif

.PHONY: all clean

all: $(TARGET)

$(TARGET): main.c
	$(CC) $(CFLAGS) main.c $(LDFLAGS) $(LIBS) -s -o $@

clean:
	-rm -f $(TARGET)
