package org.minehealth.camp;
import java.time.*;
class Clock {
 public static void main(String[] args){
  long t=Instant.parse("2026-12-25T23:59:00Z").toEpochMilli();
  if(Bell.next("05:30",t)!=t+60000L)throw new Error();
  if(Bell.next("05:29",t)!=t+86400000L)throw new Error();
  if(Bell.next("00:00",t)!=Instant.parse("2026-12-26T18:30:00Z").toEpochMilli())throw new Error();
  System.out.println("PASS Android alarm calculations, IST boundary and next day");
 }
}
