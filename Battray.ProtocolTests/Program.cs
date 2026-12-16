using Battray.Providers;

static void Check(bool ok, string test)
{
    if (!ok) throw new Exception($"Falha: {test}");
    Console.WriteLine($"OK: {test}");
}

// Vetores sintéticos (não são capturas de um M917 ou K707).
var mouse = new byte[17];
mouse[0] = 8; mouse[1] = 4; mouse[5] = 2; mouse[6] = 75;
mouse[8] = 0x0F; mouse[9] = 0xA0;
void MouseChecksum() => mouse[16] = unchecked((byte)(0x55 - mouse.Take(16).Sum(x => (int)x)));
MouseChecksum();
Check(RedragonM917Provider.Decode(mouse) is { Percent: 75, Status: ChargeStatus.Discharging }, "M917 bateria");
mouse[7] = 1; MouseChecksum();
Check(RedragonM917Provider.Decode(mouse) is { Status: ChargeStatus.Charging }, "M917 carga");
mouse[16] ^= 1;
Check(RedragonM917Provider.Decode(mouse) is null, "M917 checksum inválido");
mouse[6] = 101; MouseChecksum();
Check(RedragonM917Provider.Decode(mouse) is null, "M917 percentual inválido");
Check(RedragonM917Provider.Decode(RedragonM917Provider.MakeRequest(4)) is null, "M917 eco rejeitado");
Check(RedragonM917Provider.MakeRequest(3)[16] == 0x4A, "M917 checksum da consulta");
Check(RedragonM917Provider.Decode(mouse.AsSpan(0, 16)) is null, "M917 truncado");

var keyboard = new byte[20];
keyboard[0] = 0x13; keyboard[1] = 0x0A; keyboard[4] = 4; keyboard[5] = 5; keyboard[6] = 83;
void KeyboardChecksum() => keyboard[19] = unchecked((byte)keyboard.Take(19).Sum(x => (int)x));
KeyboardChecksum();
Check(RedragonK707Provider.Decode(keyboard) is { Percent: 83, Status: ChargeStatus.Discharging }, "K707 status 0A");
keyboard[1] = 0x4A; keyboard[4] = 0; keyboard[5] = 65; keyboard[6] = 0x10;
KeyboardChecksum();
Check(RedragonK707Provider.Decode(keyboard) is { Percent: 65, Status: ChargeStatus.Charging }, "K707 resposta 4A");
keyboard[19] ^= 1;
Check(RedragonK707Provider.Decode(keyboard) is null, "K707 checksum inválido");
keyboard[5] = 101; KeyboardChecksum();
Check(RedragonK707Provider.Decode(keyboard) is null, "K707 percentual inválido");
Check(RedragonK707Provider.Decode(RedragonK707Provider.MakeRequest(0x4A)) is null, "K707 eco rejeitado");
Check(RedragonK707Provider.MakeRequest(5)[19] == 0x19, "K707 checksum da consulta");
Check(RedragonK707Provider.Decode(keyboard.AsSpan(0, 19)) is null, "K707 truncado");
