ADDR      = $0300
JIFFIES   = $06       ; The jiffies (60ths of a second) timer count (2 bytes)
START     = $FF

SID_BASE  = $D400               ; SID registers 

SID_V1FL  = SID_BASE+0          ; Voice 1
SID_V1FH  = SID_BASE+1
SID_V1PL  = SID_BASE+2
SID_V1PH  = SID_BASE+3
SID_V1CT  = SID_BASE+4
SID_V1AD  = SID_BASE+5
SID_V1SR  = SID_BASE+6

SID_V2FL  = SID_BASE+7          ; Voice 2
SID_V2FH  = SID_BASE+8
SID_V2PL  = SID_BASE+9
SID_V2PH  = SID_BASE+10
SID_V2CT  = SID_BASE+11
SID_V2AD  = SID_BASE+12
SID_V2SR  = SID_BASE+13

SID_V3FL  = SID_BASE+14         ; Voice 3
SID_V3FH  = SID_BASE+15
SID_V3PL  = SID_BASE+16
SID_V3PH  = SID_BASE+17
SID_V3CT  = SID_BASE+18
SID_V3AD  = SID_BASE+19
SID_V3SR  = SID_BASE+20

SID_FVOL  = SID_BASE+24         ; Volume Control

COUNT     = $FF

.WORD ADDR
.WORD (ADDR + LAST - MAIN - 1)

.LOGICAL    ADDR

MAIN        CLI
            LDX #24             ; Clear SID Registers
_CLEAR      STZ SID_BASE,X
            DEX
            BPL _CLEAR

SETUP_REGISTERS       
            LDA #$0F            ; Set main volume
            STA SID_FVOL

    ; Voice1: 
            LDA #$66            ; Set frequency A4,9830, $2666         
            STA SID_V1FL
            LDA #$26
            STA SID_V1FH

            LDA #$DC            ; Set Attack: 13 Decay: 12
            STA SID_V1AD

    ; Set ADSR for Both Voices

            LDA #$18            ; Set Sustain: 1 Release: 4
            STA SID_V1SR

    ; Play Tone without Test Bit
            LDA #$11            ; Begin playing (Tri + Gate Bits)
            STA SID_V1CT
            LDA #$8F            ; Volume 15 + Voice 3 Off
            STA SID_FVOL
            LDA #60
            JSR WAIT

    ; Play Tone with Test Bit
             LDA #$19            ; (Tri + Test + Gate) Voice 1
            STA SID_V1CT
            LDA #6
            JSR WAIT
            

    ; Play Tone without Test Bit
            LDA #$11            ; Stop playing (Tri  + Gate) Voice 1
            STA SID_V1CT
            LDA #60
            JSR WAIT

    ; Play Tone Release
            LDA #$10            ; Stop playing (Tri  + Gate) Voice 1
            STA SID_V1CT
            RTS

WAIT        STA DURATION
            LDA JIFFIES
            STA START

_LOOP1      LDA JIFFIES         ; Wait 4 seconds
            SEC 
            SBC START
            CMP DURATION       
            BCC _LOOP1
            
            LDA JIFFIES
            STA START
_LOOP2      LDA JIFFIES         ; Wait 4 seconds
            SEC 
            SBC START
            CMP DURATION       
            BCC _LOOP2
            RTS

DURATION    .BYTE 0
LAST                            ; End of the entire program



.ENDLOGICAL
            