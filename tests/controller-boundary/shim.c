#include <stdint.h>
typedef struct {
  uint32_t packet;
  uint16_t buttons;
  uint8_t lt, rt;
  int16_t lx, ly, rx, ry;
} State;
static State state[4];
static int connected[4], alternate;
void SetPadSlot(int slot,int present,uint32_t packet,int buttons,int lt,int lx) {
  if(slot<0 || slot>=4)return;
  connected[slot]=present;
  state[slot]=(State){ .packet=packet, .buttons=buttons, .lt=lt, .lx=lx };
}
void SetPad(int present,uint32_t packet,int buttons,int lt,int lx) {
  SetPadSlot(0,present,packet,buttons,lt,lx);
}
void SetAlternate(int present) { alternate=present; }
uint32_t XInputGetState(uint32_t index, State *out) {
  if(index>=4 || !connected[index]) return 1167;
  *out=state[index];
  return 0;
}
typedef int (*MonitorCallback)(intptr_t,intptr_t,intptr_t,intptr_t);
int EnumDisplayMonitors(intptr_t dc,intptr_t clip,MonitorCallback cb,intptr_t data) {
  if(cb(1,dc,0,data) && alternate) return cb(2,dc,0,data);
  return 1;
}
