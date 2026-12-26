// Original short Class XII practice. First option is the key. Positions rotate on each attempt.
const groups={
Physics:`Ray optics|Two thin lenses of powers +4 D and −1.5 D touch. Find the combined focal length.|+0.40 m|−0.40 m|+2.50 m|+0.18 m|P = 4 − 1.5 = 2.5 D. Use f = 1/P in metres.
Wave optics|A double slit has d = 0.30 mm, D = 1.5 m and λ = 600 nm. Find the fringe spacing.|3 mm|0.3 mm|30 mm|1.5 mm|β = λD/d = (600 × 10⁻⁹ × 1.5)/(3 × 10⁻⁴) m.
Current electricity|A wire is stretched to twice its length at constant volume and temperature. Its initial resistance is R. What is it now?|4R|2R|R/2|R/4|The area halves. R = ρL/A increases by a factor of four.
Current electricity|A cell of emf 2 V supplies 0.5 A at a terminal voltage of 1.8 V. Find its internal resistance.|0.40 Ω|0.10 Ω|3.60 Ω|4.00 Ω|For a discharging cell, E − V = Ir. Divide 0.2 V by 0.5 A.
Moving charges|A proton moves parallel to a uniform magnetic field. How large is the magnetic force?|Zero|qvB|qvB/2|2qvB|F = qvB sin θ and sin 0° is zero.
Induction|Current in a 0.40 H coil falls uniformly from 3 A to 1 A in 0.10 s. Find the induced emf magnitude.|8 V|4 V|0.8 V|12 V|Use L × magnitude of ΔI/Δt = 0.40 × 2/0.10.
Dual nature|Above threshold, the intensity of light on a photocell doubles at fixed frequency. What increases?|Saturation current|Stopping potential|Maximum kinetic energy|Work function|More photons arrive per second. Energy per photon and work function stay fixed.
Semiconductors|A full-wave rectifier receives a 50 Hz sinusoidal input. Find the pulse frequency before filtering.|100 Hz|25 Hz|50 Hz|200 Hz|Both half cycles produce pulses, giving two per input cycle.
Electrostatics|A closed surface encloses charges +3q and −q. A charge +q lies outside. Find the net outward electric flux.|2q/ε₀|3q/ε₀|4q/ε₀|Zero|Gauss’s law counts only enclosed charge, +3q − q = +2q.
Capacitance|Two capacitors, 3 μF and 6 μF, are in series. Find the equivalent capacitance.|2 μF|9 μF|4.5 μF|18 μF|C = C₁C₂/(C₁ + C₂) = 18/9 μF.
Ray optics|An object is 30 cm in front of a convex lens of focal length 20 cm. Find the signed image distance.|+60 cm|−60 cm|+12 cm|−12 cm|Use u = −30 cm. Then 1/v = 1/f + 1/u = 1/20 − 1/30.
Ray optics|A ray goes from glass (n = 1.5) into air. What is the sine of the critical angle?|2/3|3/2|1/3|1/2|At the critical angle the refracted ray is grazing, so n₁ sin C = n₂.
Alternating current|A sinusoidal voltage has peak value 220√2 V. What is its rms value?|220 V|110 V|440 V|220√2 V|Divide the peak by √2 for a sine wave.
EM waves|Which wave has the shortest wavelength in vacuum?|X-rays|Microwaves|Infrared|Ultraviolet|Frequency increases from microwave to infrared to UV to X-rays. λ = c/f.
Atoms|For hydrogen, Eₙ = −13.6/n² eV. How much energy ionises an atom initially at n = 2?|3.4 eV|13.6 eV|10.2 eV|1.51 eV|Its energy is −3.4 eV. Ionisation brings the electron to zero.
Nuclei|The mass defect of a nucleus is 0.020 u. Take 1 u c² = 931.5 MeV. Find its binding energy.|18.63 MeV|1.863 MeV|46.58 MeV|186.3 MeV|Binding energy = Δm c² = 0.020 × 931.5 MeV.
Magnetism|A magnetic dipole of moment m is at 90° to a uniform field B. Find its torque magnitude.|mB|Zero|mB/2|2mB|The torque is mB sin θ and is greatest at 90°.
Current electricity|A wire carries 2 A for 3 minutes. How much charge passes through a cross-section?|360 C|6 C|120 C|90 C|Convert time to 180 s before using Q = It.
Electrostatics|A charge q is moved between two points on the same equipotential. Find the work done by the electric field.|0|q V|q/V|Depends on the path|Work equals q times the potential drop, which is zero.
Wave optics|For two coherent waves, the path difference is λ/4. What is the phase difference?|π/2|π/4|π|2π|Multiply the path difference by 2π/λ.
Induction|A loop of area A is in a uniform field B parallel to its plane. What is the magnetic flux?|0|BA|BA/2|2BA|Use the angle with the area normal. It is 90° here.
Dual nature|A non-relativistic electron’s momentum is tripled. What happens to its de Broglie wavelength?|It becomes one third|It triples|It stays constant|It becomes one ninth|λ = h/p, so tripling p divides the wavelength by three.
Semiconductors|How do you forward bias a p–n junction diode?|p to + and n to −|p to − and n to +|Both ends to +|Disconnect the source|The applied potential lowers the junction barrier in forward bias.
Ray optics|A concave mirror has radius of curvature 40 cm. Using the Cartesian convention with light travelling left to right, what is f?|−20 cm|+20 cm|−40 cm|+80 cm|The centre is on the incident side. f = R/2 with R = −40 cm.`,
Maths:`Determinants|Find the determinant of the matrix with rows (3, 2) and (4, 5).|7|23|−7|15|ad − bc = 15 − 8 = 7.
Matrices|A has order 2 × 3 and B has order 3 × 5. What is the order of AB?|2 × 5|3 × 3|5 × 2|Undefined|The inner dimensions match. Keep the outer dimensions.
Continuity|Define f(x) = sin(3x)/x for x ≠ 0, and f(0) = k. Which k gives continuity at zero?|3|1|0|1/3|Write 3 sin(3x)/(3x) and use the standard limit in radians.
Derivatives|If y = x eˣ, what is dy/dx?|(x + 1)eˣ|xeˣ|eˣ|x + eˣ|Differentiate each factor in turn using the product rule.
Integrals|Find ∫₀¹ 3x² dx.|1|3|1/3|0|An antiderivative is x³. Evaluate at 1 and subtract its value at 0.
Differential equations|dy/dx = 2y and y(0) = 3. Find y.|3e²ˣ|2e³ˣ|3x²|e²ˣ + 2|Separate variables and use y = Ce²ˣ. At x = 0, C = 3.
Vectors|Find the dot product of (1, 2, −1) and (2, −1, 0).|0|4|1|−2|Multiply corresponding components and sum. 2 − 2 + 0 = 0.
Probability|P(A ∩ B) = 0.12 and P(B) = 0.30. Find P(A given B).|0.4|0.036|0.18|0.7|Divide P(A ∩ B) by P(B) because B is the given event.
Inverse trigonometry|What is the principal value of sin⁻¹(sin 5π/6)?|π/6|5π/6|−π/6|π/3|The principal range is [−π/2, π/2]. The sine is 1/2.
Relations|On the integers, a R b when a − b is even. What kind of relation is R?|Equivalence|Reflexive only|Symmetric only|Neither symmetric nor reflexive|Same parity is reflexive, symmetric and transitive.
Applications of derivatives|At what x does f(x) = x² − 6x + 10 attain its minimum?|3|−3|1|6|f′ = 2x − 6 vanishes at x = 3 and f″ = 2 is positive.
Area under curves|Find the area between y = x and y = x² on [0,1].|1/6|1/3|1/2|5/6|Integrate upper minus lower, x − x², from 0 to 1.
3D geometry|Which direction ratios describe the line from (1, 0, 2) to (4, 2, 1)?|(3, 2, −1)|(5, 2, 3)|(3, 2, 1)|(4, 2, 1)|Subtract the starting coordinates from the end coordinates.
Linear programming|The feasible triangle has vertices (0,0), (2,0), (0,3). Find the maximum value of 3x + 4y.|12|6|18|9|Evaluate at each corner. The three values are 0, 6 and 12.
Probability|Two fair dice are thrown. Given the first die is 4, what is the probability the sum is 9?|1/6|1/9|1/12|1/36|The second die must show 5. There are six equally likely results.
Integrals|Which function has derivative 1/(1 + x²)?|tan⁻¹ x|sin⁻¹ x|ln(1 + x²)|tan x|Differentiate the inverse tangent or use x = tan θ.`,
Chemistry:`Haloalkanes|Bromoethane is heated with aqueous KOH. What is the major organic product?|Ethanol|Ethene|Ethane|Ethanal|Aqueous hydroxide favours substitution. Alcoholic KOH and heat would favour elimination.
Solutions|Dissolve 0.50 mol of glucose in 250 g of water. Find the molality.|2 mol kg⁻¹|0.125 mol kg⁻¹|0.5 mol kg⁻¹|4 mol kg⁻¹|Use kilograms of solvent. 0.50/0.250 = 2.
Electrochemistry|For Zn and Cu, E° values for reduction are −0.76 V and +0.34 V. Find E° for the spontaneous cell.|+1.10 V|−1.10 V|−0.42 V|+0.42 V|Copper is the cathode. E°cell = 0.34 − (−0.76).
Kinetics|A first-order reaction has k = 0.0693 min⁻¹. Find its half-life.|10 min|1 min|5 min|20 min|t½ = 0.693/k for first-order reactions.
Coordination compounds|Find the oxidation state of cobalt in [Co(NH₃)₅Cl]²⁺.|+3|+1|+2|+4|Ammonia is neutral and the chloride ligand contributes −1. x − 1 = 2.
Alcohols and phenols|Phenol reacts with bromine water at room temperature. What precipitates?|2,4,6-Tribromophenol|Bromobenzene|Phenyl bromide|Benzoic acid|The strongly activating OH group directs substitution to both ortho positions and para.
Aldehydes and ketones|Which reagent distinguishes propanal from propanone by a silver mirror?|Tollens’ reagent|2,4-DNP|Aqueous NaCl|Ethanol|Propanal reduces the silver complex. Both compounds would react with 2,4-DNP.
Amines|Which amine gives the carbylamine test?|Aniline|Dimethylamine|Triethylamine|N-methylaniline|Only primary amines respond. Aniline has an NH₂ group bonded to one phenyl group.
Biomolecules|Which sugar is non-reducing?|Sucrose|Glucose|Maltose|Lactose|Both anomeric carbons in sucrose participate in its glycosidic bond.
d and f block|What chiefly causes lanthanoid contraction?|Poor shielding by 4f electrons|Loss of all 4f electrons|Decrease in nuclear charge|Increased shielding by 4f electrons|With increasing atomic number, the 4f electrons shield poorly, so effective nuclear charge rises.
Electrochemistry|How many moles of electrons are needed to deposit 1 mol of Al from Al³⁺?|3|1|2|6|Al³⁺ + 3e⁻ → Al.
Kinetics|The rate law is r = k[A]²[B]. Find the overall order.|3|2|1|Zero|Sum the exponents in the experimentally determined rate law.
Haloarenes|Why does chlorobenzene resist ordinary nucleophilic substitution?|Resonance gives C–Cl partial double-bond character|Carbon is sp³|The bond is purely ionic|Chlorine is positively charged throughout|Delocalisation makes the aryl carbon–chlorine bond shorter and stronger.
Carboxylic acids|Which substance releases CO₂ on addition to aqueous NaHCO₃?|Ethanoic acid|Ethanol|Phenol|Ethanal|A carboxylic acid protonates bicarbonate, giving water and carbon dioxide.
Solutions|Which colligative property is most convenient for determining the molar mass of proteins at room temperature?|Osmotic pressure|Boiling point elevation|Freezing point depression|Relative lowering of vapour pressure|Even very dilute solutions give measurable osmotic pressures at room temperature.
Coordination compounds|What is the coordination number of Co in [Co(en)₃]³⁺? Each en is bidentate.|6|3|2|9|Three ligands each donate through two donor atoms.`,
'Computer Science':`Python|What is printed by print("BOARDS"[1:5:2])?|OR|OA|BR|ARD|Indices 1 and 3 are taken. The stop index is excluded.
Stacks|A stack receives 3, 7, 2 in that order. What does one pop return?|2|3|7|12|A stack uses last in, first out.
SQL|A column contains 10, NULL and 20. What does COUNT(column) return?|2|3|30|1|COUNT(column) ignores NULL. COUNT(*) counts all three rows.
SQL|Which clause filters groups after GROUP BY?|HAVING|WHERE|ORDER BY|DISTINCT|WHERE filters rows before aggregation. HAVING filters the grouped results.
Files|Which Python text mode appends without truncating an existing file?|a|w|r|x|Mode a puts new writes at the end.
Networks|Which device routes packets between IP networks?|Router|Repeater|Hub|Modem only|A router chooses the next hop using the destination IP address.`,
English:`The Last Lesson|Why is M. Hamel’s class the last French lesson?|An order requires German to be taught instead|The school is closing for summer|Franz is leaving the village|A new French textbook is due|The order from Berlin changes the language of instruction, giving the lesson its urgency.
Lost Spring|Which industry shapes Mukesh’s family life in Firozabad?|Bangle making|Tea picking|Car repair|Carpet weaving|Mukesh wants to become a motor mechanic despite his family’s hereditary occupation.
Deep Water|What does Douglas finally test by swimming in open water?|Whether he has overcome his fear|His racing speed|His diving technique|The depth of the pool|He checks that fear no longer controls him outside the instructor’s lessons.
My Mother at Sixty-six|What do the sprinting trees contrast with?|The ageing mother’s stillness|The noise of the airport|The poet’s childhood home|The flight schedule|The vitality of the passing scene sharpens the contrast with the mother’s frailty.
The Third Level|What does Galesburg in 1894 represent for Charley?|An escape to a simpler life|A promotion|A business opportunity|A court appearance|His imagined destination offers refuge from anxiety in modern life.
The Rattrap|Why does the peddler compare the world to a rattrap?|Material temptations act as bait|He plans to capture a rat|He wants to work in an iron mill|He admires machinery|Offers of comfort and wealth tempt people into trouble, just as bait lures a rat.`
}
export const quick=Object.entries(groups).flatMap(([subject,lines],s)=>lines.split('\n').map((line,i)=>{
 const [chapter,prompt,correct,b,c,d,answer]=line.split('|')
 return {id:'Q'+s+'-'+(i+1),subject,chapter,prompt,choices:[correct,b,c,d],answer,marks:1,kind:'Recall',secs:45}
}))

