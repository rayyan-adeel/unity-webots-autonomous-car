from vehicle import Driver
TIME_STEP = 32

def main():
    driver = Driver()

    camera = driver.getDevice("camera")
    camera.enable(TIME_STEP)
    width = camera.getWidth()

    sensors = []
    sensor_names = ['front_left', 'front_center', 'front_right']
    for name in sensor_names:
        s = driver.getDevice(name)
        s.enable(TIME_STEP)
        sensors.append(s)

    driver.setCruisingSpeed(15.0)

    last_steering = 0.0
    course_completed = False

    # --- STATE MACHINE ---
    # States: 'follow_line', 'swerving', 'recovering'
    state = 'follow_line'
    swerve_direction = 0.0
    swerve_timer = 0      # counts steps spent swerving
    recover_timer = 0     # counts steps spent recovering

    SWERVE_STEPS = 10     # ~320ms of swerving
    RECOVER_STEPS = 15    # ~480ms of recovery (returning to line)
    SWERVE_SPEED = 8.0    # slow down while dodging
    THRESHOLD = 700.0

    while driver.step() != -1:

        # --- LOCKOUT: course finished ---
        if course_completed:
            driver.setCruisingSpeed(0.0)
            driver.setBrakeIntensity(1.0)
            driver.setSteeringAngle(0.0)
            continue

        # --- LINE FOLLOWING (always compute, apply only when needed) ---
        image = camera.getImage()
        yellow_pixels = []
        scan_row = 20

        for x in range(width):
            r = camera.imageGetRed(image, width, x, scan_row)
            g = camera.imageGetGreen(image, width, x, scan_row)
            b = camera.imageGetBlue(image, width, x, scan_row)
            if r > 120 and g > 120 and b < 100:
                yellow_pixels.append(x)

        if yellow_pixels:
            avg_x = sum(yellow_pixels) / len(yellow_pixels)
            steering_bias = (avg_x - (width / 2)) / (width / 2)
            line_steering = steering_bias * 0.8
            last_steering = line_steering
        else:
            line_steering = last_steering

        # --- READ SENSORS ---
        left_dist   = sensors[0].getValue()
        center_dist = sensors[1].getValue()
        right_dist  = sensors[2].getValue()

        # --- FINISH LINE CHECK (always active, overrides everything) ---
        blocked_pairs = (
            (left_dist  < THRESHOLD and center_dist < THRESHOLD) or
            (right_dist < THRESHOLD and center_dist < THRESHOLD) or
            (left_dist  < THRESHOLD and right_dist  < THRESHOLD)
        )
        if blocked_pairs:
            print("Finish line blockade! Braking forever...")
            course_completed = True
            continue

        # --- STATE MACHINE ---
        if state == 'follow_line':
            obstacle = (
                left_dist   < THRESHOLD or
                center_dist < THRESHOLD or
                right_dist  < THRESHOLD
            )
            if obstacle:
                print("Obstacle! Swerving...")
                # Pick direction: go toward the side with MORE space
                if left_dist > right_dist:
                    swerve_direction = -0.45   # steer left
                else:
                    swerve_direction = 0.45    # steer right
                state = 'swerving'
                swerve_timer = 0

            else:
                driver.setBrakeIntensity(0.0)
                driver.setCruisingSpeed(15.0)
                driver.setSteeringAngle(line_steering)

        elif state == 'swerving':
            driver.setCruisingSpeed(SWERVE_SPEED)   # slow down!
            driver.setBrakeIntensity(0.0)
            driver.setSteeringAngle(swerve_direction)
            swerve_timer += 1

            if swerve_timer >= SWERVE_STEPS:
                print("Swerve done, recovering to line...")
                state = 'recovering'
                recover_timer = 0

        elif state == 'recovering':
            # Gently steer back using the line camera
            driver.setCruisingSpeed(10.0)
            driver.setBrakeIntensity(0.0)
            driver.setSteeringAngle(line_steering)
            recover_timer += 1

            if recover_timer >= RECOVER_STEPS:
                print("Back on line!")
                driver.setCruisingSpeed(15.0)
                state = 'follow_line'

if __name__ == '__main__':
    main(